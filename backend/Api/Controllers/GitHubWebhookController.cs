using ChangeTrace.Api.Api.Filters;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using ChangeTrace.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>
/// Recebe o webhook do GitHub. A assinatura e conferida pelo GitHubSignatureFilter antes de chegar aqui;
/// as regras de entrada do push ficam no PushEventService.
/// </summary>
[ApiController]
[Route("api/github")]
public class GitHubWebhookController : ControllerBase
{
    private readonly IPushEventService _pushEventService;

    public GitHubWebhookController(IPushEventService pushEventService)
    {
        _pushEventService = pushEventService;
    }

    [HttpPost("webhook")]
    [TypeFilter(typeof(GitHubSignatureFilter))]
    public async Task<IActionResult> Receive([FromBody] PushEventPayload payload, CancellationToken cancellationToken)
    {
        // o GitHub manda outros eventos (ping, issues...) pro mesmo endereco; so push interessa
        var eventName = Request.Headers["X-GitHub-Event"].ToString();

        if (eventName != "push")
        {
            return NoContent();
        }

        var registration = await _pushEventService.RegisterAsync(payload, cancellationToken);

        // push ignorado (repositorio nao cadastrado, inativo ou outra branch)
        if (registration == null)
        {
            return NoContent();
        }

        return Accepted(new { pushEventId = registration.PushEventId, commits = registration.QueuedCommits });
    }
}
