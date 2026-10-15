using AgenteDocumentacao.Api.Dtos;
using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Api.Controllers;

[ApiController]
[Route("api")]
public class AnnotationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AnnotationsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("commits/{commitId:int}/annotations")]
    public async Task<ActionResult<IReadOnlyList<CommitAnnotationResponse>>> List(
        int commitId, CancellationToken cancellationToken)
    {
        var commitExiste = await _db.Commits.AnyAsync(x => x.Id == commitId, cancellationToken);

        if (!commitExiste)
            return NotFound();

        return await _db.CommitAnnotations
            .AsNoTracking()
            .Where(x => x.CommitId == commitId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new CommitAnnotationResponse(
                x.Id, x.Content, x.Author, x.CreatedAt, x.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    [HttpPost("commits/{commitId:int}/annotations")]
    public async Task<ActionResult<CommitAnnotationResponse>> Create(
        int commitId, CreateAnnotationRequest request, CancellationToken cancellationToken)
    {
        var commitExiste = await _db.Commits.AnyAsync(x => x.Id == commitId, cancellationToken);

        if (!commitExiste)
            return NotFound();

        var annotation = new CommitAnnotation
        {
            CommitId = commitId,
            Content = request.Content,
            Author = request.Author,
            CreatedAt = DateTime.UtcNow
        };

        _db.CommitAnnotations.Add(annotation);
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(List), new { commitId }, ToResponse(annotation));
    }

    [HttpPut("annotations/{id:int}")]
    public async Task<ActionResult<CommitAnnotationResponse>> Update(
        int id, UpdateAnnotationRequest request, CancellationToken cancellationToken)
    {
        var annotation = await _db.CommitAnnotations
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (annotation is null)
            return NotFound();

        annotation.Content = request.Content;
        annotation.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return ToResponse(annotation);
    }

    [HttpDelete("annotations/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var annotation = await _db.CommitAnnotations
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (annotation is null)
            return NotFound();

        _db.CommitAnnotations.Remove(annotation);
        await _db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private static CommitAnnotationResponse ToResponse(CommitAnnotation annotation) =>
        new(annotation.Id, annotation.Content, annotation.Author,
            annotation.CreatedAt, annotation.UpdatedAt);
}
