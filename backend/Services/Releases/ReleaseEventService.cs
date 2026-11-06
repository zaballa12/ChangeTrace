using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Releases;

public interface IReleaseEventService
{
    Task<int?> HandleEventAsync(ReleaseEventPayload payload, CancellationToken cancellationToken);
}

public sealed class ReleaseEventService : IReleaseEventService
{
    private readonly AppDbContext _db;
    private readonly IReleaseMirrorService _releaseMirrorService;
    private readonly ILogger<ReleaseEventService> _logger;

    public ReleaseEventService(
        AppDbContext db,
        IReleaseMirrorService releaseMirrorService,
        ILogger<ReleaseEventService> logger)
    {
        _db = db;
        _releaseMirrorService = releaseMirrorService;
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

            var release = await _releaseMirrorService.SavePublishedAsync(
                repository, githubRelease, CommitStatus.Pending, cancellationToken);
            return release.Id;
        }

        if (payload.Action == "unpublished")
        {
            return await _releaseMirrorService.TurnIntoDraftAsync(repository, githubRelease, cancellationToken);
        }

        if (payload.Action == "deleted")
        {
            return await _releaseMirrorService.DeleteAsync(repository, githubRelease, cancellationToken);
        }

        return null;
    }
}
