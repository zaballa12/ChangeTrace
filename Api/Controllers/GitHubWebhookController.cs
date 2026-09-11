using AgenteDocumentacao.Api.Filters;
using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Integrations.GitHub.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace AgenteDocumentacao.Api.Controllers;

[ApiController]
[Route("api/github")]
public class GitHubWebhookController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<GitHubWebhookController> _logger;

    public GitHubWebhookController(AppDbContext db, ILogger<GitHubWebhookController> logger)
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

        var pushEvent = new PushEvent
        {
            RepositoryId = payload.Repository?.Id ?? 0,
            RepositoryName = payload.Repository?.Name ?? string.Empty,
            RepositoryFullName = payload.Repository?.FullName ?? string.Empty,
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

        foreach (var commit in payload.Commits)
        {
            pushEvent.Commits.Add(new CommitQueue
            {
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
            pushEvent.RepositoryFullName, pushEvent.Ref, pushEvent.Commits.Count);

        return Accepted(new { pushEventId = pushEvent.Id, commits = pushEvent.Commits.Count });
    }
}
