using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Commits;
using ChangeTrace.Api.Services.Releases;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>
/// Releases. So HTTP: as consultas ficam no ReleaseQueryService e as escritas no ReleaseService
/// (que fala com o GitHub). Recusa do GitHub vira 400 com a mensagem pra tela.
/// </summary>
[ApiController]
[Route("api/releases")]
public class ReleasesController : ControllerBase
{
    private readonly IReleaseQueryService _releaseQueryService;
    private readonly IReleaseService _releaseService;
    private readonly ICommitQueueService _commitQueueService;

    public ReleasesController(
        IReleaseQueryService releaseQueryService,
        IReleaseService releaseService,
        ICommitQueueService commitQueueService)
    {
        _releaseQueryService = releaseQueryService;
        _releaseService = releaseService;
        _commitQueueService = commitQueueService;
    }

    /// <summary>Releases com filtros: rascunhos primeiro, depois da mais recente pra mais antiga.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ReleaseListItemResponse>>> List(
        [FromQuery] ListReleasesRequest request, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.ListAsync(request, cancellationToken);
    }

    /// <summary>Resumo dos commits que ainda nao sairam em nenhuma versao.</summary>
    [HttpGet("unreleased")]
    public async Task<ActionResult<UnreleasedSummaryResponse>> Unreleased(
        [FromQuery] int repositoryId, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.GetUnreleasedAsync(repositoryId, cancellationToken);
    }

    /// <summary>Manda pra fila os commits em desenvolvimento que nao foram analisados (ou falharam).</summary>
    [HttpPost("unreleased/analyze")]
    public async Task<ActionResult<QueueAnalysisResponse>> AnalyzeUnreleased(
        [FromQuery] int repositoryId, CancellationToken cancellationToken)
    {
        var queued = await _commitQueueService.QueueUnreleasedAsync(repositoryId, cancellationToken);

        return new QueueAnalysisResponse(queued);
    }

    /// <summary>Tags que ja existem no GitHub, pra escolher ao criar a release.</summary>
    [HttpGet("tags")]
    public async Task<ActionResult<IReadOnlyList<string>>> Tags(
        [FromQuery] int repositoryId, CancellationToken cancellationToken)
    {
        var tags = await _releaseService.ListTagsAsync(repositoryId, cancellationToken);

        return Ok(tags);
    }

    /// <summary>Quais commits entrariam numa release com esta tag, antes de publicar.</summary>
    [HttpPost("preview")]
    public async Task<ActionResult<ReleasePreviewResponse>> Preview(
        ReleasePreviewRequest request, CancellationToken cancellationToken)
    {
        return await _releaseService.PreviewAsync(request, cancellationToken);
    }

    /// <summary>Release com o mini dashboard e os commits.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReleaseDetailResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.GetAsync(id, cancellationToken);
    }

    /// <summary>Cria um rascunho. Fica so no ChangeTrace ate ser publicado.</summary>
    [HttpPost]
    public async Task<ActionResult<ReleaseDetailResponse>> Create(
        CreateReleaseRequest request, CancellationToken cancellationToken)
    {
        var id = await _releaseService.CreateDraftAsync(request, cancellationToken);
        var release = await _releaseQueryService.GetAsync(id, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, release);
    }

    /// <summary>Altera a release. Publicada: titulo, notas e pre-release vao pro GitHub.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ReleaseDetailResponse>> Update(
        int id, UpdateReleaseRequest request, CancellationToken cancellationToken)
    {
        await _releaseService.UpdateAsync(id, request, cancellationToken);

        return await _releaseQueryService.GetAsync(id, cancellationToken);
    }

    /// <summary>Publica o rascunho no GitHub.</summary>
    [HttpPost("{id:int}/publish")]
    public async Task<ActionResult<ReleaseDetailResponse>> Publish(int id, CancellationToken cancellationToken)
    {
        await _releaseService.PublishAsync(id, cancellationToken);

        return await _releaseQueryService.GetAsync(id, cancellationToken);
    }

    /// <summary>Manda pra fila os commits da release que nao foram analisados (ou falharam).</summary>
    [HttpPost("{id:int}/analyze")]
    public async Task<ActionResult<QueueAnalysisResponse>> Analyze(int id, CancellationToken cancellationToken)
    {
        var queued = await _commitQueueService.QueueReleaseAsync(id, cancellationToken);

        return new QueueAnalysisResponse(queued);
    }

    /// <summary>Exclui a release, aqui e no GitHub. A tag continua existindo.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _releaseService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }
}
