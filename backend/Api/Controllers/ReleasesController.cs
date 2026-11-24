using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Commits;
using ChangeTrace.Api.Services.Releases;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

[ApiController]
[Route("api/releases")]
public class ReleasesController : ControllerBase
{
    private readonly IReleaseQueryService _releaseQueryService;
    private readonly IReleaseService _releaseService;
    private readonly ICommitQueueService _commitQueueService;
    private readonly IReleaseContentService _releaseContentService;

    public ReleasesController(
        IReleaseQueryService releaseQueryService,
        IReleaseService releaseService,
        ICommitQueueService commitQueueService,
        IReleaseContentService releaseContentService)
    {
        _releaseQueryService = releaseQueryService;
        _releaseService = releaseService;
        _commitQueueService = commitQueueService;
        _releaseContentService = releaseContentService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ReleaseListItemResponse>>> List(
        [FromQuery] ListReleasesRequest request, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.ListAsync(request, cancellationToken);
    }

    [HttpGet("unreleased")]
    public async Task<ActionResult<UnreleasedSummaryResponse>> Unreleased(
        [FromQuery] int repositoryId, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.GetUnreleasedAsync(repositoryId, cancellationToken);
    }

    [HttpPost("unreleased/analyze")]
    public async Task<ActionResult<QueueAnalysisResponse>> AnalyzeUnreleased(
        [FromQuery] int repositoryId, CancellationToken cancellationToken)
    {
        var queued = await _commitQueueService.QueueUnreleasedAsync(repositoryId, cancellationToken);

        return new QueueAnalysisResponse(queued);
    }

    [HttpGet("tags")]
    public async Task<ActionResult<IReadOnlyList<string>>> Tags(
        [FromQuery] int repositoryId, CancellationToken cancellationToken)
    {
        var tags = await _releaseService.ListTagsAsync(repositoryId, cancellationToken);

        return Ok(tags);
    }

    [HttpPost("preview")]
    public async Task<ActionResult<ReleasePreviewResponse>> Preview(
        ReleasePreviewRequest request, CancellationToken cancellationToken)
    {
        return await _releaseService.PreviewAsync(request, cancellationToken);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReleaseDetailResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.GetAsync(id, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<ReleaseDetailResponse>> Create(
        CreateReleaseRequest request, CancellationToken cancellationToken)
    {
        var id = await _releaseService.CreateDraftAsync(request, cancellationToken);
        var release = await _releaseQueryService.GetAsync(id, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, release);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ReleaseDetailResponse>> Update(
        int id, UpdateReleaseRequest request, CancellationToken cancellationToken)
    {
        await _releaseService.UpdateAsync(id, request, cancellationToken);

        return await _releaseQueryService.GetAsync(id, cancellationToken);
    }

    [HttpPost("{id:int}/publish")]
    public async Task<ActionResult<ReleaseDetailResponse>> Publish(int id, CancellationToken cancellationToken)
    {
        await _releaseService.PublishAsync(id, cancellationToken);

        return await _releaseQueryService.GetAsync(id, cancellationToken);
    }

    [HttpPost("{id:int}/analyze")]
    public async Task<ActionResult<QueueAnalysisResponse>> Analyze(int id, CancellationToken cancellationToken)
    {
        var queued = await _commitQueueService.QueueReleaseAsync(id, cancellationToken);

        return new QueueAnalysisResponse(queued);
    }

    [HttpGet("{id:int}/content")]
    public async Task<ActionResult<ReleaseContentResponse>> GetContent(int id, CancellationToken cancellationToken)
    {
        return await _releaseContentService.GetAsync(id, cancellationToken);
    }

    [HttpPost("{id:int}/content")]
    public async Task<IActionResult> GenerateContent(int id, CancellationToken cancellationToken)
    {
        await _releaseContentService.QueueGenerationAsync(id, cancellationToken);

        return NoContent();
    }

    [HttpPut("{id:int}/content/items/{itemId:int}")]
    public async Task<IActionResult> UpdateContentItem(
        int id, int itemId, UpdateReleaseContentItemRequest request, CancellationToken cancellationToken)
    {
        await _releaseContentService.UpdateItemAsync(id, itemId, request, cancellationToken);

        return NoContent();
    }

    /// <summary>Exclui a release, aqui e no GitHub. A tag continua existindo.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _releaseService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }
}
