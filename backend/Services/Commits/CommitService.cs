using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Commits;

public interface ICommitService
{
    Task<PagedResult<CommitListItemResponse>> ListAsync(
        ListCommitsRequest request, CancellationToken cancellationToken);

    Task<CommitDetailResponse> GetAsync(int id, CancellationToken cancellationToken);

    Task<List<CommitAnalysis>> ListAnalysesSinceAsync(
        int repositoryId, DateTime? since, int limit, CancellationToken cancellationToken);
}

/// <summary>
/// Consultas de commits. Aqui a resposta e montada dentro da propria consulta (Select),
/// e nao com From depois: o banco devolve so as colunas usadas, sem carregar
/// entidades inteiras (o repositorio, por exemplo, traz o icone junto).
/// </summary>
public sealed class CommitService : ICommitService
{
    private const int MaxPageSize = 100;

    private readonly AppDbContext _db;

    public CommitService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<CommitListItemResponse>> ListAsync(
        ListCommitsRequest request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        var query = _db.Commits.AsNoTracking();

        if (request.RepositoryId != null)
        {
            query = query.Where(x => x.RepositoryId == request.RepositoryId);
        }

        if (request.From != null)
        {
            query = query.Where(x => x.CommitTimestamp >= request.From);
        }

        if (request.To != null)
        {
            query = query.Where(x => x.CommitTimestamp <= request.To);
        }

        if (!string.IsNullOrWhiteSpace(request.Author))
        {
            query = query.Where(x => x.AuthorName != null && x.AuthorName.Contains(request.Author));
        }

        if (request.Criticality != null)
        {
            query = query.Where(x => x.Analysis!.Criticality == request.Criticality);
        }

        if (request.ChangeType != null)
        {
            query = query.Where(x => x.Analysis!.ChangeType == request.ChangeType);
        }

        if (!string.IsNullOrWhiteSpace(request.Module))
        {
            query = query.Where(x => x.Analysis!.Modules.Any(m => m.ModuleName == request.Module));
        }

        if (request.ReleaseId != null)
        {
            query = query.Where(x => x.ReleaseId == request.ReleaseId);
        }

        if (request.Unreleased)
        {
            // em desenvolvimento: solto ou no rascunho, que ainda nao saiu
            query = query.Where(x => x.ReleaseId == null || x.Release!.Status == ReleaseStatus.Draft);
        }

        if (request.Status != null)
        {
            query = query.Where(x => x.Status == request.Status);
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await Sort(query, request.SortBy, request.SortDesc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CommitListItemResponse(
                x.Id,
                x.CommitSha,
                x.Message,
                x.Tickets,
                x.AuthorName,
                x.CommitTimestamp,
                x.Additions,
                x.Deletions,
                x.ChangedFilesCount,
                x.Status,
                x.Repository!.FullName,
                x.Analysis != null ? x.Analysis.ChangeType : null,
                x.Analysis != null ? x.Analysis.Criticality : null,
                x.Analysis != null ? x.Analysis.Summary : null,
                x.ReleaseId,
                x.Release != null ? x.Release.TagName : null))
            .ToListAsync(cancellationToken);

        return new PagedResult<CommitListItemResponse>(items, page, pageSize, totalItems);
    }

    // coluna desconhecida ou vazia cai na ordem padrao: mais recentes primeiro.
    // O Id no final desempata, pra paginacao nao repetir nem pular commit
    private static IQueryable<Commit> Sort(IQueryable<Commit> query, string? sortBy, bool desc)
    {
        IOrderedQueryable<Commit> ordered;

        switch (sortBy)
        {
            case "message":
                ordered = desc ? query.OrderByDescending(x => x.Message) : query.OrderBy(x => x.Message);
                break;
            case "author":
                ordered = desc ? query.OrderByDescending(x => x.AuthorName) : query.OrderBy(x => x.AuthorName);
                break;
            case "date":
                ordered = desc ? query.OrderByDescending(x => x.CommitTimestamp) : query.OrderBy(x => x.CommitTimestamp);
                break;
            case "changes":
                ordered = desc
                    ? query.OrderByDescending(x => x.Additions + x.Deletions)
                    : query.OrderBy(x => x.Additions + x.Deletions);
                break;
            case "type":
                ordered = desc
                    ? query.OrderByDescending(x => x.Analysis!.ChangeType)
                    : query.OrderBy(x => x.Analysis!.ChangeType);
                break;
            case "criticality":
                ordered = desc
                    ? query.OrderByDescending(x => x.Analysis!.Criticality)
                    : query.OrderBy(x => x.Analysis!.Criticality);
                break;
            case "status":
                ordered = desc ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status);
                break;
            default:
                return query.OrderByDescending(x => x.CommitTimestamp).ThenByDescending(x => x.Id);
        }

        return ordered.ThenByDescending(x => x.CommitTimestamp).ThenByDescending(x => x.Id);
    }

    // analises mais recentes primeiro, com o commit e os modulos. since nulo: desde o comeco
    public async Task<List<CommitAnalysis>> ListAnalysesSinceAsync(
        int repositoryId, DateTime? since, int limit, CancellationToken cancellationToken)
    {
        var query = _db.CommitAnalyses
            .AsNoTracking()
            .Include(x => x.Commit)
            .Include(x => x.Modules)
            .Where(x => x.Commit!.RepositoryId == repositoryId);

        if (since != null)
        {
            query = query.Where(x => x.AnalyzedAt > since);
        }

        return await query
            .OrderByDescending(x => x.AnalyzedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<CommitDetailResponse> GetAsync(int id, CancellationToken cancellationToken)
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
                x.ReleaseId,
                x.Release != null ? x.Release.TagName : null,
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
                        x.Analysis.UserChanges,
                        x.Analysis.AttentionPoints,
                        x.Analysis.Location,
                        x.Analysis.ChangesDatabase,
                        x.Analysis.ChangesApi,
                        x.Analysis.AddsDependency,
                        x.Analysis.ChangesConfig,
                        x.Analysis.HasTests,
                        x.Analysis.ReviewEffort,
                        x.Analysis.Confidence,
                        x.Analysis.Provider,
                        x.Analysis.Model,
                        x.Analysis.AnalyzedAt,
                        x.Analysis.Modules.Select(m => m.ModuleName).ToList())))
            .FirstOrDefaultAsync(cancellationToken);

        if (commit == null)
        {
            throw new NotFoundException($"Commit {id} não encontrado.");
        }

        return commit;
    }
}
