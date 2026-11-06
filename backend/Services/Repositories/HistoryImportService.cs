using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.GitHub;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using ChangeTrace.Api.Services.Commits;
using ChangeTrace.Api.Services.Releases;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Repositories;

public interface IHistoryImportService
{
    /// <summary>Quantas releases e commits a importacao vai trazer, pra tela mostrar antes de confirmar.</summary>
    Task<HistoryImportPreviewResponse> GetPreviewAsync(int repositoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Importacao inicial: todos os commits da branch e todas as releases do GitHub. So pode ser feita uma vez.
    /// </summary>
    /// <exception cref="ConflictException">Ja importado.</exception>
    Task<RepositoryResponse> ImportAsync(
        int repositoryId, ImportHistoryRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Importacao inicial do repositorio. Trazer e barato (so mensagem, autor e data); analisar e caro.
/// Por isso tudo entra como "nao analisado" e cada um manda pra fila quando quiser (release,
/// em desenvolvimento ou commit). So os em desenvolvimento podem ir pra fila ja na importacao.
///
/// 1. Todos os commits da branch monitorada.
/// 2. Todas as releases publicadas, da menor versao pra maior, cada uma com o intervalo dela;
///    a mais antiga, sem anterior, fica com todos os commits ate a tag dela.
/// 3. O que sobrou sem release e o "em desenvolvimento".
/// Roda na propria requisicao.
/// </summary>
public sealed class HistoryImportService : IHistoryImportService
{
    private readonly AppDbContext _db;
    private readonly IGitHubClient _github;
    private readonly IReleaseMirrorService _releaseMirrorService;
    private readonly ICommitQueueService _commitQueueService;
    private readonly ILogger<HistoryImportService> _logger;

    public HistoryImportService(
        AppDbContext db,
        IGitHubClient github,
        IReleaseMirrorService releaseMirrorService,
        ICommitQueueService commitQueueService,
        ILogger<HistoryImportService> logger)
    {
        _db = db;
        _github = github;
        _releaseMirrorService = releaseMirrorService;
        _commitQueueService = commitQueueService;
        _logger = logger;
    }

    public async Task<HistoryImportPreviewResponse> GetPreviewAsync(
        int repositoryId, CancellationToken cancellationToken)
    {
        var repository = await FindRepositoryAsync(repositoryId, cancellationToken);
        var branch = repository.Settings!.Branch;

        var releases = await ListPublishedReleasesAsync(repository, cancellationToken);
        var branchCommits = await _github.ListCommitsAsync(repository, branch, null, cancellationToken);
        var commits = CountWithoutMerges(branchCommits);

        // sem release nenhuma, todo o historico esta "em desenvolvimento"
        var developmentCommits = commits;

        if (releases.Count > 0)
        {
            var lastTag = releases[releases.Count - 1].TagName;
            var compared = await _github.CompareCommitsAsync(repository, lastTag, branch, cancellationToken);

            if (compared == null)
            {
                developmentCommits = 0;
            }
            else
            {
                developmentCommits = CountWithoutMerges(compared);
            }
        }

        return new HistoryImportPreviewResponse(releases.Count, commits, developmentCommits);
    }

    public async Task<RepositoryResponse> ImportAsync(
        int repositoryId, ImportHistoryRequest request, CancellationToken cancellationToken)
    {
        var repository = await FindRepositoryAsync(repositoryId, cancellationToken);

        if (repository.HistoryImportedAt != null)
        {
            throw new ConflictException("A importação inicial deste repositório já foi feita.");
        }

        var commitsAntes = await CountCommitsAsync(repository, cancellationToken);

        // 1. a branch inteira: a release mais antiga usa esses commits como "ja conhecidos"
        var branchCommits = await _github.ListCommitsAsync(
            repository, repository.Settings!.Branch, null, cancellationToken);

        await AddNewCommitsAsync(repository, branchCommits, cancellationToken);

        // 2. releases da menor versao pra maior: cada uma pega so o intervalo dela.
        // Cada release e gravada na hora: se algo falhar no meio, nada fica duplicado
        var releases = await ListPublishedReleasesAsync(repository, cancellationToken);

        foreach (var githubRelease in releases)
        {
            await _releaseMirrorService.SavePublishedAsync(
                repository, githubRelease, CommitStatus.NotAnalyzed, cancellationToken);
        }

        // 3. o que sobrou sem release e o desenvolvimento atual
        var queued = 0;

        if (request.AnalyzeDevelopment)
        {
            queued = await _commitQueueService.QueueUnreleasedAsync(repository.Id, cancellationToken);
        }

        var commitsDepois = await CountCommitsAsync(repository, cancellationToken);

        repository.HistoryImportedAt = DateTime.UtcNow;
        repository.HistoryImportReleases = releases.Count;
        repository.HistoryImportedCommits = commitsDepois - commitsAntes;

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Importacao inicial de {Repository}: {Releases} release(s), {Count} commit(s), {Queued} na fila",
            repository.FullName, releases.Count, repository.HistoryImportedCommits, queued);

        return RepositoryResponse.From(repository);
    }

    /// <summary>Grava como "nao analisado" os commits que ainda nao estao no banco. Merges sao ignorados.</summary>
    private async Task AddNewCommitsAsync(
        Repository repository, IReadOnlyList<GitHubCommitListItem> githubCommits, CancellationToken cancellationToken)
    {
        // commits que ja estao no banco (vieram pelo webhook) nao entram de novo
        var existingShas = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id)
            .Select(x => x.CommitSha)
            .ToListAsync(cancellationToken);

        var existing = new HashSet<string>(existingShas);

        foreach (var githubCommit in githubCommits)
        {
            if (GitHubCommitMapper.IsMerge(githubCommit))
            {
                continue;
            }

            if (existing.Contains(githubCommit.Sha))
            {
                continue;
            }

            _db.Commits.Add(GitHubCommitMapper.ToCommit(repository.Id, githubCommit, CommitStatus.NotAnalyzed));
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Releases publicadas no GitHub, da menor versao pra maior. Rascunhos de la ficam de fora.</summary>
    private async Task<List<GitHubReleaseResponse>> ListPublishedReleasesAsync(
        Repository repository, CancellationToken cancellationToken)
    {
        var releases = await _github.ListReleasesAsync(repository, cancellationToken);
        var published = new List<GitHubReleaseResponse>();

        foreach (var release in releases)
        {
            if (!release.Draft)
            {
                published.Add(release);
            }
        }

        published.Sort((a, b) => ReleaseVersion.Compare(a.TagName, b.TagName));

        return published;
    }

    private static int CountWithoutMerges(IReadOnlyList<GitHubCommitListItem> commits)
    {
        var count = 0;

        foreach (var commit in commits)
        {
            if (!GitHubCommitMapper.IsMerge(commit))
            {
                count++;
            }
        }

        return count;
    }

    private async Task<int> CountCommitsAsync(Repository repository, CancellationToken cancellationToken)
    {
        return await _db.Commits.CountAsync(x => x.RepositoryId == repository.Id, cancellationToken);
    }

    /// <exception cref="NotFoundException">Repositorio nao cadastrado.</exception>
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
}
