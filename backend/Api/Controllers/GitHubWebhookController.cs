using System.Text.Json;
using ChangeTrace.Api.Api.Filters;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using ChangeTrace.Api.Services.Commits;
using ChangeTrace.Api.Services.Releases;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>
/// Recebe o webhook do GitHub. A assinatura e conferida pelo GitHubSignatureFilter antes de chegar aqui.
/// O mesmo endereco recebe todos os eventos; o cabecalho X-GitHub-Event diz qual e:
///   - push: commits na branch de desenvolvimento (PushEventService);
///   - release: release publicada, editada, excluida ou despublicada (ReleaseEventService).
/// Outros eventos (ping...) sao ignorados.
/// </summary>
[ApiController]
[Route("api/github")]
public class GitHubWebhookController : ControllerBase
{
    // mesmo jeito que o MVC le o corpo: os DTOs dizem o nome de cada campo com JsonPropertyName
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPushEventService _pushEventService;
    private readonly IReleaseEventService _releaseEventService;

    public GitHubWebhookController(IPushEventService pushEventService, IReleaseEventService releaseEventService)
    {
        _pushEventService = pushEventService;
        _releaseEventService = releaseEventService;
    }

    /// <summary>
    /// O corpo chega como JSON cru porque o formato depende do evento: so da pra
    /// converter depois de ler o cabecalho.
    /// </summary>
    [HttpPost("webhook")]
    [TypeFilter(typeof(GitHubSignatureFilter))]
    public async Task<IActionResult> Receive([FromBody] JsonElement body, CancellationToken cancellationToken)
    {
        var eventName = Request.Headers["X-GitHub-Event"].ToString();

        if (eventName == "push")
        {
            return await ReceivePushAsync(body, cancellationToken);
        }

        if (eventName == "release")
        {
            return await ReceiveReleaseAsync(body, cancellationToken);
        }

        return NoContent();
    }

    private async Task<IActionResult> ReceivePushAsync(JsonElement body, CancellationToken cancellationToken)
    {
        var payload = body.Deserialize<PushEventPayload>(JsonOptions);

        if (payload == null)
        {
            return BadRequest();
        }

        var registration = await _pushEventService.RegisterAsync(payload, cancellationToken);

        // push ignorado (repositorio nao cadastrado, inativo ou outra branch)
        if (registration == null)
        {
            return NoContent();
        }

        return Accepted(new { pushEventId = registration.PushEventId, commits = registration.QueuedCommits });
    }

    private async Task<IActionResult> ReceiveReleaseAsync(JsonElement body, CancellationToken cancellationToken)
    {
        var payload = body.Deserialize<ReleaseEventPayload>(JsonOptions);

        if (payload == null)
        {
            return BadRequest();
        }

        var releaseId = await _releaseEventService.HandleEventAsync(payload, cancellationToken);

        // evento ignorado (repositorio nao cadastrado, rascunho do GitHub, acao que nao interessa)
        if (releaseId == null)
        {
            return NoContent();
        }

        return Accepted(new { releaseId, action = payload.Action });
    }
}
