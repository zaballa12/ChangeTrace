using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Releases;

public interface IReleaseSyncService
{
    /// <summary>
    /// Aplica um evento "release" do webhook. Devolve o id da release no ChangeTrace,
    /// ou null quando o evento e ignorado (repositorio nao cadastrado, rascunho do GitHub, acao que nao interessa).
    /// </summary>
    Task<int?> HandleEventAsync(ReleaseEventPayload payload, CancellationToken cancellationToken);

    /// <summary>
    /// Cria ou atualiza a copia de uma release publicada no GitHub e vincula os commits dela.
    /// Usado pelo webhook, pela publicacao no ChangeTrace e pela importacao inicial.
    /// newCommitStatus: como entram os commits que ainda nao estao no ChangeTrace
    /// (Pending vai pra fila; NotAnalyzed na importacao do historico).
    /// </summary>
    Task<Release> SavePublishedAsync(
        Repository repository,
        GitHubReleaseResponse githubRelease,
        CommitStatus newCommitStatus,
        CancellationToken cancellationToken);
}

/// <summary>
/// Mantem as releases do ChangeTrace iguais as do GitHub, que e a fonte da verdade.
/// A release e achada pelo id do GitHub: evento repetido so atualiza, e a release criada
/// pelo proprio ChangeTrace (que ja guarda o id) nao duplica quando o webhook volta.
/// Rascunho do GitHub nao entra: rascunho so existe no ChangeTrace.
/// </summary>
public sealed class ReleaseSyncService : IReleaseSyncService
{
    private readonly AppDbContext _db;
    private readonly IReleaseCommitService _releaseCommitService;
    private readonly ILogger<ReleaseSyncService> _logger;

    public ReleaseSyncService(
        AppDbContext db,
        IReleaseCommitService releaseCommitService,
        ILogger<ReleaseSyncService> logger)
    {
        _db = db;
        _releaseCommitService = releaseCommitService;
        _logger = logger;
    }

    public async Task<int?> HandleEventAsync(ReleaseEventPayload payload, CancellationToken cancellationToken)
    {
        long gitHubRepositoryId = 0;

        if (payload.Repository != null)
        {
            gitHubRepositoryId = payload.Repository.Id;
        }

        var repository = await _db.Repositories
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.GitHubRepositoryId == gitHubRepositoryId, cancellationToken);

        if (repository == null || repository.Settings == null || !repository.Settings.IsActive)
        {
            _logger.LogInformation("Release de {Repo} ignorada (repositorio nao cadastrado ou inativo)",
                payload.Repository?.FullName);
            return null;
        }

        var githubRelease = payload.Release;

        // published: ficou publica (release ou pre-release). edited: alterada.
        // created, released e prereleased chegam junto com o published e sao ignorados
        if (payload.Action == "published" || payload.Action == "edited")
        {
            // rascunho editado no GitHub: nao espelhamos rascunho de la
            if (githubRelease.Draft)
            {
                return null;
            }

            var release = await SavePublishedAsync(repository, githubRelease, CommitStatus.Pending, cancellationToken);
            return release.Id;
        }

        if (payload.Action == "unpublished")
        {
            return await TurnIntoDraftAsync(repository, githubRelease, cancellationToken);
        }

        if (payload.Action == "deleted")
        {
            return await DeleteAsync(repository, githubRelease, cancellationToken);
        }

        return null;
    }

    public async Task<Release> SavePublishedAsync(
        Repository repository,
        GitHubReleaseResponse githubRelease,
        CommitStatus newCommitStatus,
        CancellationToken cancellationToken)
    {
        var release = await FindAsync(repository, githubRelease, cancellationToken);
        var isNew = release == null;

        // os commits dependem da tag: precisa revincular se a release e nova,
        // se trocou de tag, ou se estava como rascunho (sem commits)
        var needsLink = isNew;

        if (release == null)
        {
            release = new Release
            {
                RepositoryId = repository.Id,
                CreatedAt = githubRelease.CreatedAt.UtcDateTime
            };

            _db.Releases.Add(release);
        }
        else if (release.TagName != githubRelease.TagName || release.Status == ReleaseStatus.Draft)
        {
            needsLink = true;
        }

        release.GitHubReleaseId = githubRelease.Id;
        release.TagName = githubRelease.TagName;
        release.Target = githubRelease.TargetCommitish;
        release.Title = githubRelease.Name;
        release.Notes = githubRelease.Body;
        release.IsPrerelease = githubRelease.Prerelease;
        release.Status = ReleaseStatus.Published;
        release.AuthorLogin = githubRelease.Author?.Login;
        release.PublishedAt = githubRelease.PublishedAt?.UtcDateTime;
        release.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        if (needsLink)
        {
            // os da tag antiga voltam pra "em desenvolvimento" antes de vincular pela tag atual
            if (!isNew)
            {
                await UnlinkCommitsAsync(release, cancellationToken);
            }

            await _releaseCommitService.LinkCommitsAsync(repository, release, newCommitStatus, cancellationToken);
        }

        _logger.LogInformation("Release {Tag} de {Repository} sincronizada (nova: {IsNew})",
            release.TagName, repository.FullName, isNew);

        return release;
    }

    /// <summary>
    /// Voltou a ser rascunho no GitHub: aqui tambem vira rascunho, com titulo e notas mantidos.
    /// Sem tag publicada, ela nao tem commits.
    /// </summary>
    private async Task<int?> TurnIntoDraftAsync(
        Repository repository, GitHubReleaseResponse githubRelease, CancellationToken cancellationToken)
    {
        var release = await FindAsync(repository, githubRelease, cancellationToken);

        if (release == null)
        {
            return null;
        }

        await UnlinkCommitsAsync(release, cancellationToken);

        release.Status = ReleaseStatus.Draft;
        release.Target = githubRelease.TargetCommitish;
        release.PublishedAt = null;
        release.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Release {Tag} de {Repository} voltou a ser rascunho", release.TagName, repository.FullName);

        return release.Id;
    }

    /// <summary>Apagada no GitHub: apaga aqui. Os commits voltam pra "em desenvolvimento" pelo banco.</summary>
    private async Task<int?> DeleteAsync(
        Repository repository, GitHubReleaseResponse githubRelease, CancellationToken cancellationToken)
    {
        var release = await FindAsync(repository, githubRelease, cancellationToken);

        if (release == null)
        {
            return null;
        }

        _db.Releases.Remove(release);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Release {Tag} de {Repository} excluida", release.TagName, repository.FullName);

        return release.Id;
    }

    /// <summary>
    /// Acha pelo id do GitHub. Se nao achar, tenta um rascunho do ChangeTrace com a mesma tag:
    /// alguem pode ter publicado no GitHub a versao que ja estava rascunhada aqui.
    /// </summary>
    private async Task<Release?> FindAsync(
        Repository repository, GitHubReleaseResponse githubRelease, CancellationToken cancellationToken)
    {
        var byId = await _db.Releases
            .FirstOrDefaultAsync(x => x.GitHubReleaseId == githubRelease.Id, cancellationToken);

        if (byId != null)
        {
            return byId;
        }

        return await _db.Releases
            .FirstOrDefaultAsync(
                x => x.RepositoryId == repository.Id
                     && x.TagName == githubRelease.TagName
                     && x.GitHubReleaseId == null,
                cancellationToken);
    }

    private async Task UnlinkCommitsAsync(Release release, CancellationToken cancellationToken)
    {
        await _db.Commits
            .Where(x => x.ReleaseId == release.Id)
            .ExecuteUpdateAsync(x => x.SetProperty(c => c.ReleaseId, (int?)null), cancellationToken);
    }
}
