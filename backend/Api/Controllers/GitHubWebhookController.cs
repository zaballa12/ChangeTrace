using AgenteDocumentacao.Api.Filters;
using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Integrations.GitHub.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Api.Controllers;

[ApiController]
[Route("api/github")]
public class GitHubWebhookController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<GitHubWebhookController> _logger;

    public GitHubWebhookController(
        AppDbContext db,
        ILogger<GitHubWebhookController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpPost("webhook")]
    [TypeFilter(typeof(GitHubSignatureFilter))]
    public async Task<IActionResult> Receive([FromBody] PushEventPayload payload, CancellationToken cancellationToken)
    {
        var eventName = Request.Headers["X-GitHub-Event"].ToString();
        if (eventName != "push")
            return NoContent();

        // o payload diz de qual repositorio do GitHub veio; so processamos os cadastrados e ativos
        var gitHubRepositoryId = payload.Repository?.Id ?? 0;
        var repository = await _db.Repositories
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.GitHubRepositoryId == gitHubRepositoryId, cancellationToken);

        if (repository?.Settings is null || !repository.Settings.IsActive)
        {
            _logger.LogInformation("Push de {Repo} ignorado (repositorio nao cadastrado ou inativo)",
                payload.Repository?.FullName);
            return NoContent();
        }

        // cada repositorio monitora a sua branch; o Ref vem como "refs/heads/main"
        if (payload.Ref != $"refs/heads/{repository.Settings.Branch}")
        {
            _logger.LogInformation("Push em {Ref} ignorado (monitorando apenas {Branch})",
                payload.Ref, repository.Settings.Branch);
            return NoContent();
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

        // commits que ja entraram na fila antes (reentrega do webhook, force push, branch nova)
        var receivedShas = payload.Commits.Select(x => x.Id).ToList();
        var existingShas = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id && receivedShas.Contains(x.CommitSha))
            .Select(x => x.CommitSha)
            .ToListAsync(cancellationToken);

        foreach (var commit in payload.Commits.DistinctBy(x => x.Id))
        {
            if (existingShas.Contains(commit.Id))
                continue;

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

        return Accepted(new { pushEventId = pushEvent.Id, commits = pushEvent.Commits.Count });
    }
}
