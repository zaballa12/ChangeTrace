using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Commits;

/// <summary>Push registrado: o evento gravado e quantos commits entraram na fila.</summary>
public sealed record PushRegistration(int PushEventId, int QueuedCommits);

public interface IPushEventService
{
    /// <summary>
    /// Grava o push e coloca os commits novos na fila de analise.
    /// Devolve null quando o push e ignorado: repositorio nao cadastrado, inativo ou outra branch.
    /// </summary>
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
    private readonly ILogger<PushEventService> _logger;

    public PushEventService(AppDbContext db, ILogger<PushEventService> logger)
    {
        _db = db;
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

        var repository = await _db.Repositories
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.GitHubRepositoryId == gitHubRepositoryId, cancellationToken);

        if (repository == null || repository.Settings == null || !repository.Settings.IsActive)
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

        // commits que ja entraram na fila antes (reentrega do webhook, force push, importacao do historico)
        var receivedShas = payload.Commits.Select(x => x.Id).ToList();
        var existingShas = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id && receivedShas.Contains(x.CommitSha))
            .Select(x => x.CommitSha)
            .ToListAsync(cancellationToken);

        foreach (var commit in payload.Commits.DistinctBy(x => x.Id))
        {
            if (existingShas.Contains(commit.Id))
            {
                continue;
            }

            pushEvent.Commits.Add(new Commit
            {
                RepositoryId = repository.Id,
                CommitSha = commit.Id,
                Message = commit.Message,
                AuthorName = commit.Author?.Name,
                AuthorEmail = commit.Author?.Email,
                CommitTimestamp = commit.Timestamp.UtcDateTime,
                CommitUrl = commit.Url,
                CreatedAt = DateTime.UtcNow
            });
        }

        _db.PushEvents.Add(pushEvent);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Push em {Repo} {Ref}: {Total} commit(s) na fila",
            repository.FullName, pushEvent.Ref, pushEvent.Commits.Count);

        return new PushRegistration(pushEvent.Id, pushEvent.Commits.Count);
    }
}
