using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Commits;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>Anotacoes nos commits. So HTTP: as regras ficam no AnnotationService.</summary>
[ApiController]
[Route("api")]
public class AnnotationsController : ControllerBase
{
    private readonly IAnnotationService _annotationService;

    public AnnotationsController(IAnnotationService annotationService)
    {
        _annotationService = annotationService;
    }

    [HttpGet("commits/{commitId:int}/annotations")]
    public async Task<ActionResult<IReadOnlyList<CommitAnnotationResponse>>> List(
        int commitId, CancellationToken cancellationToken)
    {
        var annotations = await _annotationService.ListAsync(commitId, cancellationToken);

        return Ok(annotations);
    }

    [HttpPost("commits/{commitId:int}/annotations")]
    public async Task<ActionResult<CommitAnnotationResponse>> Create(
        int commitId, CreateAnnotationRequest request, CancellationToken cancellationToken)
    {
        var annotation = await _annotationService.CreateAsync(commitId, request, cancellationToken);

        return CreatedAtAction(nameof(List), new { commitId }, annotation);
    }

    [HttpPut("annotations/{id:int}")]
    public async Task<ActionResult<CommitAnnotationResponse>> Update(
        int id, UpdateAnnotationRequest request, CancellationToken cancellationToken)
    {
        return await _annotationService.UpdateAsync(id, request, cancellationToken);
    }

    [HttpDelete("annotations/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _annotationService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }
}
