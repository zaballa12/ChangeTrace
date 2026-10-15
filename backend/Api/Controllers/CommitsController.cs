using AgenteDocumentacao.Api.Dtos;
using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Api.Controllers;

[ApiController]
[Route("api/commits")]
public class CommitsController : ControllerBase
{
    private const int MaxPageSize = 100;

    private readonly AppDbContext _db;

    public CommitsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Lista commits do mais recente para o mais antigo, com filtros opcionais.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<CommitListItemResponse>>> List(
        [FromQuery] int? repositoryId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? author,
        [FromQuery] Criticality? criticality,
        [FromQuery] ChangeType? changeType,
        [FromQuery] string? module,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.Commits.AsNoTracking();

        if (repositoryId is not null)
            query = query.Where(x => x.RepositoryId == repositoryId);

        if (from is not null)
            query = query.Where(x => x.CommitTimestamp >= from);

        if (to is not null)
            query = query.Where(x => x.CommitTimestamp <= to);

        if (!string.IsNullOrWhiteSpace(author))
            query = query.Where(x => x.AuthorName != null && x.AuthorName.Contains(author));

        if (criticality is not null)
            query = query.Where(x => x.Analysis!.Criticality == criticality);

        if (changeType is not null)
            query = query.Where(x => x.Analysis!.ChangeType == changeType);

        if (!string.IsNullOrWhiteSpace(module))
            query = query.Where(x => x.Analysis!.Modules.Any(m => m.ModuleName == module));

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CommitTimestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CommitListItemResponse(
                x.Id,
                x.CommitSha,
                x.Message,
                x.AuthorName,
                x.CommitTimestamp,
                x.Additions,
                x.Deletions,
                x.ChangedFilesCount,
                x.Status,
                x.Repository!.FullName,
                x.Analysis != null ? x.Analysis.ChangeType : null,
                x.Analysis != null ? x.Analysis.Criticality : null,
                x.Analysis != null ? x.Analysis.IsBreakingChange : null,
                x.Analysis != null ? x.Analysis.Summary : null))
            .ToListAsync(cancellationToken);

        return new PagedResult<CommitListItemResponse>(items, page, pageSize, totalItems);
    }

    /// <summary>Commit com arquivos alterados, analise e anotacoes.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CommitDetailResponse>> GetById(
        int id, CancellationToken cancellationToken)
    {
        var commit = await _db.Commits
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new CommitDetailResponse(
                x.Id,
                x.CommitSha,
                x.Message,
                x.AuthorName,
                x.AuthorEmail,
                x.CommitTimestamp,
                x.CommitUrl,
                x.Additions,
                x.Deletions,
                x.ChangedFilesCount,
                x.Status,
                x.CreatedAt,
                x.StartedAt,
                x.ProcessedAt,
                x.ErrorMessage,
                x.Repository!.FullName,
                x.Files
                    .OrderBy(f => f.FileName)
                    .Select(f => new CommitFileResponse(
                        f.FileName, f.Status, f.Additions, f.Deletions, f.Changes, f.PreviousFileName))
                    .ToList(),
                x.Analysis == null
                    ? null
                    : new CommitAnalysisResponse(
                        x.Analysis.Summary,
                        x.Analysis.ChangeType,
                        x.Analysis.Criticality,
                        x.Analysis.FunctionalImpact,
                        x.Analysis.TechnicalImpact,
                        x.Analysis.IsBreakingChange,
                        x.Analysis.Confidence,
                        x.Analysis.Provider,
                        x.Analysis.Model,
                        x.Analysis.AnalyzedAt,
                        x.Analysis.Modules.Select(m => m.ModuleName).ToList()),
                x.Annotations
                    .OrderByDescending(a => a.CreatedAt)
                    .Select(a => new CommitAnnotationResponse(
                        a.Id, a.Content, a.Author, a.CreatedAt, a.UpdatedAt))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (commit is null)
            return NotFound();

        return commit;
    }
}
