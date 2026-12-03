using System.Net;
using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.GitHub;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Releases;

public interface IReleaseService
{
    Task<IReadOnlyList<string>> ListTagsAsync(int repositoryId, CancellationToken cancellationToken);

    Task<ReleasePreviewResponse> PreviewAsync(ReleasePreviewRequest request, CancellationToken cancellationToken);

    Task<Release?> FindDraftAsync(int repositoryId, CancellationToken cancellationToken);

    Task<int> CreateDraftAsync(CreateReleaseRequest request, CancellationToken cancellationToken);

    Task UpdateAsync(int id, UpdateReleaseRequest request, CancellationToken cancellationToken);

    /// <summary>Publica o rascunho no GitHub, que cria a tag no target se ela nao existir.</summary>
    Task PublishAsync(int id, CancellationToken cancellationToken);

    /// <summary>Exclui a release. Se ela existe no GitHub, exclui la tambem (a tag continua).</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}

/// <summary>
/// Releases criadas e alteradas pelo ChangeTrace. O GitHub e a fonte da verdade: toda escrita
/// numa release publicada vai primeiro pra la, e a copia daqui e atualizada com o que o GitHub
/// devolveu, pelo mesmo caminho do webhook (ReleaseMirrorService). Rascunho fica so aqui.
/// </summary>
public sealed class ReleaseService : IReleaseService
{
    private readonly AppDbContext _db;
    private readonly IGitHubClient _github;
    private readonly IReleaseCommitService _releaseCommitService;
    private readonly IReleaseMirrorService _releaseMirrorService;
    private readonly ILogger<ReleaseService> _logger;

    public ReleaseService(
        AppDbContext db,
        IGitHubClient github,
        IReleaseCommitService releaseCommitService,
        IReleaseMirrorService releaseMirrorService,
        ILogger<ReleaseService> logger)
    {
        _db = db;
        _github = github;
        _releaseCommitService = releaseCommitService;
        _releaseMirrorService = releaseMirrorService;
        _logger = logger;
    }

    public async Task<IReadOnlyList<string>> ListTagsAsync(int repositoryId, CancellationToken cancellationToken)
    {
        var repository = await FindRepositoryAsync(repositoryId, cancellationToken);
        var tags = await _github.ListTagsAsync(repository, cancellationToken);

        var names = new List<string>();

        foreach (var tag in tags)
        {
            names.Add(tag.Name);
        }

        return names;
    }

    public async Task<ReleasePreviewResponse> PreviewAsync(
        ReleasePreviewRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.TagName))
        {
            throw new BusinessException("Informe a tag pra ver a prévia.");
        }

        var repository = await FindRepositoryAsync(request.RepositoryId, cancellationToken);
        var tagName = request.TagName.Trim();

        // tag que ja existe: o intervalo termina nela; tag nova: termina no target, onde ela vai nascer
        var tagExists = await TagExistsAsync(repository, tagName, cancellationToken);
        var headRef = tagName;

        if (!tagExists)
        {
            headRef = ResolveTarget(repository, request.Target);
        }

        var candidates = await _releaseCommitService.FindCommitsAsync(repository, tagName, headRef, cancellationToken);

        // o que o ChangeTrace ja sabe de cada commit: tipo analisado e release em que ja esta
        var shas = candidates.Select(x => x.Sha).ToList();
        var known = await _db.Commits
            .AsNoTracking()
            .Where(x => x.RepositoryId == repository.Id && shas.Contains(x.CommitSha))
            .Select(x => new
            {
                x.CommitSha,
                ChangeType = x.Analysis != null ? (ChangeType?)x.Analysis.ChangeType : null,
                ReleaseTag = x.Release != null ? x.Release.TagName : null
            })
            .ToListAsync(cancellationToken);

        var commits = new List<ReleasePreviewCommitResponse>();

        foreach (var candidate in candidates)
        {
            if (candidate.IsMerge())
            {
                continue;
            }

            ChangeType? changeType = null;
            string? releaseTag = null;
            var conhecido = known.FirstOrDefault(x => x.CommitSha == candidate.Sha);

            if (conhecido != null)
            {
                changeType = conhecido.ChangeType;
                releaseTag = conhecido.ReleaseTag;
            }

            string? authorName = null;
            DateTime commitTimestamp = default;
            var author = candidate.Commit.Author;

            if (author != null)
            {
                authorName = author.Name;
                commitTimestamp = author.Date.UtcDateTime;
            }

            commits.Add(new ReleasePreviewCommitResponse(
                candidate.Sha,
                candidate.Commit.Message,
                authorName,
                commitTimestamp,
                changeType,
                releaseTag));
        }

        return new ReleasePreviewResponse(tagExists, headRef, commits);
    }

    // um rascunho por vez: e nele que os commits novos vao entrando
    public async Task<Release?> FindDraftAsync(int repositoryId, CancellationToken cancellationToken)
    {
        return await _db.Releases
            .FirstOrDefaultAsync(x => x.RepositoryId == repositoryId && x.Status == ReleaseStatus.Draft, cancellationToken);
    }

    public async Task<int> CreateDraftAsync(CreateReleaseRequest request, CancellationToken cancellationToken)
    {
        var repository = await FindRepositoryAsync(request.RepositoryId, cancellationToken);
        var tagName = request.TagName.Trim();

        await EnsureTagIsFreeAsync(repository.Id, tagName, null, cancellationToken);

        var draft = await FindDraftAsync(repository.Id, cancellationToken);

        if (draft != null)
        {
            throw new ConflictException($"Já existe o rascunho {draft.TagName}. Publique ou exclua ele antes de criar outro.");
        }

        await EnsureParentIsValidAsync(repository.Id, null, request.ParentReleaseId, cancellationToken);

        var release = new Release
        {
            RepositoryId = repository.Id,
            TagName = tagName,
            Target = ResolveTarget(repository, request.Target),
            Title = request.Title,
            Notes = request.Notes,
            IsPrerelease = request.IsPrerelease,
            ParentReleaseId = request.ParentReleaseId,
            Status = ReleaseStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Releases.Add(release);
        await _db.SaveChangesAsync(cancellationToken);

        // os commits desde a ultima versao publicada ja entram no rascunho
        await _releaseCommitService.LinkCommitsAsync(repository, release, CommitStatus.Pending, cancellationToken);

        return release.Id;
    }

    public async Task UpdateAsync(int id, UpdateReleaseRequest request, CancellationToken cancellationToken)
    {
        var release = await FindReleaseAsync(id, cancellationToken);
        var repository = release.Repository!;

        await EnsureParentIsValidAsync(repository.Id, release.Id, request.ParentReleaseId, cancellationToken);

        if (release.Status == ReleaseStatus.Draft)
        {
            var tagName = request.TagName.Trim();

            await EnsureTagIsFreeAsync(repository.Id, tagName, release.Id, cancellationToken);

            // o target nao muda depois de criado: os commits ja foram vinculados por ele
            release.TagName = tagName;
            release.Title = request.Title;
            release.Notes = request.Notes;
            release.IsPrerelease = request.IsPrerelease;
            release.ParentReleaseId = request.ParentReleaseId;
            release.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            // pega o que chegou no branch desde a criacao (sem webhook, os commits novos so entram assim)
            await _releaseCommitService.LinkCommitsAsync(repository, release, CommitStatus.Pending, cancellationToken);
            return;
        }

        // publicada: a alteracao vai pro GitHub, e a copia daqui fica com o que ele devolver
        var githubRequest = new GitHubReleaseRequest
        {
            Name = request.Title,
            Body = request.Notes,
            Prerelease = request.IsPrerelease
        };

        var githubRelease = await CallGitHubAsync(
            () => _github.UpdateReleaseAsync(repository, release.GitHubReleaseId!.Value, githubRequest, cancellationToken));

        await _releaseMirrorService.SavePublishedAsync(repository, githubRelease, CommitStatus.Pending, cancellationToken);

        // a versao principal so existe aqui: o GitHub nao sabe dela
        release.ParentReleaseId = request.ParentReleaseId;
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task PublishAsync(int id, CancellationToken cancellationToken)
    {
        var release = await FindReleaseAsync(id, cancellationToken);
        var repository = release.Repository!;

        if (release.Status == ReleaseStatus.Published)
        {
            throw new ConflictException("Esta release já está publicada.");
        }

        var githubRequest = new GitHubReleaseRequest
        {
            TagName = release.TagName,
            TargetCommitish = release.Target,
            Name = release.Title,
            Body = release.Notes,
            Prerelease = release.IsPrerelease,
            Draft = false
        };

        GitHubReleaseResponse githubRelease;

        if (release.GitHubReleaseId != null)
        {
            // ja existe como rascunho no GitHub (foi despublicada la): publica a mesma, sem criar outra
            githubRelease = await CallGitHubAsync(
                () => _github.UpdateReleaseAsync(repository, release.GitHubReleaseId.Value, githubRequest, cancellationToken));
        }
        else
        {
            githubRelease = await CallGitHubAsync(
                () => _github.CreateReleaseAsync(repository, githubRequest, cancellationToken));

            // grava o id antes de sincronizar: o webhook que volta do GitHub acha a release por ele
            release.GitHubReleaseId = githubRelease.Id;
            await _db.SaveChangesAsync(cancellationToken);
        }

        await _releaseMirrorService.SavePublishedAsync(repository, githubRelease, CommitStatus.Pending, cancellationToken);

        _logger.LogInformation("Release {Tag} de {Repository} publicada pelo ChangeTrace",
            release.TagName, repository.FullName);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var release = await FindReleaseAsync(id, cancellationToken);
        var repository = release.Repository!;

        if (release.GitHubReleaseId != null)
        {
            try
            {
                await _github.DeleteReleaseAsync(repository, release.GitHubReleaseId.Value, cancellationToken);
            }
            catch (GitHubApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                // ja nao existe no GitHub: segue excluindo aqui
            }
            catch (GitHubApiException ex)
            {
                throw ToBusinessException(ex);
            }
        }

        // os commits voltam pra "em desenvolvimento" pelo banco
        _db.Releases.Remove(release);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Release {Tag} de {Repository} excluida pelo ChangeTrace",
            release.TagName, repository.FullName);
    }

    /// <summary>Uma release por tag no repositorio, como no GitHub.</summary>
    // hotfix aponta pra versao principal, e so tem um nivel
    private async Task EnsureParentIsValidAsync(
        int repositoryId, int? releaseId, int? parentReleaseId, CancellationToken cancellationToken)
    {
        if (parentReleaseId == null)
        {
            return;
        }

        if (parentReleaseId == releaseId)
        {
            throw new BusinessException("Uma versão não pode ser hotfix dela mesma.");
        }

        var parent = await _db.Releases
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == parentReleaseId && x.RepositoryId == repositoryId, cancellationToken);

        if (parent == null)
        {
            throw new NotFoundException($"Release {parentReleaseId} não encontrada neste repositório.");
        }

        if (parent.ParentReleaseId != null)
        {
            throw new BusinessException($"A {parent.TagName} já é hotfix de outra versão. Escolha a versão principal.");
        }

        if (releaseId != null)
        {
            var hasHotfixes = await _db.Releases.AnyAsync(x => x.ParentReleaseId == releaseId, cancellationToken);

            if (hasHotfixes)
            {
                throw new BusinessException("Esta versão tem hotfixes vinculados, então não pode virar hotfix de outra.");
            }
        }
    }

    private async Task EnsureTagIsFreeAsync(
        int repositoryId, string tagName, int? ignoreReleaseId, CancellationToken cancellationToken)
    {
        if (tagName.Length == 0)
        {
            throw new BusinessException("Informe a tag da release.");
        }

        var emUso = await _db.Releases.AnyAsync(
            x => x.RepositoryId == repositoryId && x.TagName == tagName && x.Id != ignoreReleaseId,
            cancellationToken);

        if (emUso)
        {
            throw new ConflictException($"Já existe uma release com a tag {tagName}.");
        }
    }

    private async Task<bool> TagExistsAsync(Repository repository, string tagName, CancellationToken cancellationToken)
    {
        var tags = await _github.ListTagsAsync(repository, cancellationToken);

        foreach (var tag in tags)
        {
            if (tag.Name == tagName)
            {
                return true;
            }
        }

        return false;
    }

    private static string ResolveTarget(Repository repository, string? target)
    {
        if (!string.IsNullOrWhiteSpace(target))
        {
            return target.Trim();
        }

        return repository.Settings!.Branch;
    }

    private static async Task<GitHubReleaseResponse> CallGitHubAsync(Func<Task<GitHubReleaseResponse>> call)
    {
        try
        {
            return await call();
        }
        catch (GitHubApiException ex)
        {
            throw ToBusinessException(ex);
        }
    }

    private static BusinessException ToBusinessException(GitHubApiException ex)
    {
        if (ex.StatusCode == HttpStatusCode.Forbidden || ex.StatusCode == HttpStatusCode.NotFound)
        {
            return new BusinessException(
                "O GitHub recusou: o token precisa da permissão Contents: Read and write pra mexer em releases, ou a release não existe mais lá.");
        }

        if (ex.Message.Contains("already_exists"))
        {
            return new BusinessException("O GitHub recusou: essa tag já tem uma release lá.");
        }

        return new BusinessException($"O GitHub recusou: {ex.Message}");
    }

    private async Task<Repository> FindRepositoryAsync(int repositoryId, CancellationToken cancellationToken)
    {
        var repository = await _db.Repositories
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.Id == repositoryId, cancellationToken);

        if (repository == null || repository.Settings == null)
        {
            throw new NotFoundException($"Repositório {repositoryId} não encontrado.");
        }

        return repository;
    }

    private async Task<Release> FindReleaseAsync(int id, CancellationToken cancellationToken)
    {
        var release = await _db.Releases
            .Include(x => x.Repository!).ThenInclude(x => x.Settings)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (release == null || release.Repository == null || release.Repository.Settings == null)
        {
            throw new NotFoundException($"Release {id} não encontrada.");
        }

        return release;
    }
}
