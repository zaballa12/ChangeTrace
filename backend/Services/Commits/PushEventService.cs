using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using ChangeTrace.Api.Services.Releases;
using ChangeTrace.Api.Services.Repositories;

namespace ChangeTrace.Api.Services.Commits;

public sealed record PushRegistration(int PushEventId, int QueuedCommits);

public interface IPushEventService
{
    Task<PushRegistration?> RegisterAsync(PushEventPayload payload, CancellationToken cancellationToken);
}

/// <summary>
/// Regras de entrada dos pushes que chegam pelo webhook do GitHub.
/// So interessa a branch de desenvolvimento (Settings.Branch): commits de outras branches
/// chegam depois por ela, quando forem mergeados.
/// </summary>
public sealed class PushEventService : IPushEventService
{
    private readonly AppDbContext _db;
    private readonly IRepositoryService _repositoryService;
    private readonly ICommitService _commitService;
    private readonly IReleaseService _releaseService;
    private readonly ILogger<PushEventService> _logger;

    public PushEventService(
        AppDbContext db,
        IRepositoryService repositoryService,
        ICommitService commitService,
        IReleaseService releaseService,
        ILogger<PushEventService> logger)
    {
        _db = db;
        _repositoryService = repositoryService;
        _commitService = commitService;
        _releaseService = releaseService;
        _logger = logger;
    }

    public async Task<PushRegistration?> RegisterAsync(
        PushEventPayload payload, CancellationToken cancellationToken)
    {
        // o payload diz de qual repositorio do GitHub veio; so processamos os cadastrados e ativos
        long gitHubRepositoryId = 0;

        if (payload.Repository != null)
        {
            gitHubRepositoryId = payload.Repository.Id;
        }

        var repository = await _repositoryService.FindByGitHubIdAsync(gitHubRepositoryId, cancellationToken);

        if (repository?.Settings == null)
        {
            _logger.LogInformation("Push de {Repo} ignorado (repositorio nao cadastrado ou inativo)",
                payload.Repository?.FullName);
            return null;
        }

        // cada repositorio monitora a sua branch; o Ref vem como "refs/heads/main"
        if (payload.Ref != $"refs/heads/{repository.Settings.Branch}")
        {
            _logger.LogInformation("Push em {Ref} ignorado (monitorando apenas {Branch})",
                payload.Ref, repository.Settings.Branch);
            return null;
        }

        var pushEvent = new PushEvent
        {
            RepositoryId = repository.Id,
            Ref = payload.Ref,
            BeforeSha = payload.Before,
            AfterSha = payload.After,
            PusherName = payload.Pusher?.Name,
            SenderLogin = payload.Sender?.Login,
            IsCreated = payload.Created,
            IsDeleted = payload.Deleted,
            IsForced = payload.Forced,
            CompareUrl = payload.Compare,
            ReceivedAt = DateTime.UtcNow
        };

        // com rascunho aberto nesse branch, o commit novo ja entra nele
        var draft = await _releaseService.FindDraftAsync(repository.Id, cancellationToken);
        int? draftId = draft?.Target == repository.Settings.Branch ? draft.Id : null;

        _db.PushEvents.Add(pushEvent);
        await _db.SaveChangesAsync(cancellationToken);

        var created = await _commitService.CreateFromPushAsync(
            repository, pushEvent.Id, payload.Commits, draftId, cancellationToken);

        _logger.LogInformation("Push em {Repo} {Ref}: {Total} commit(s) na fila",
            repository.FullName, pushEvent.Ref, created);

        return new PushRegistration(pushEvent.Id, created);
    }
}
