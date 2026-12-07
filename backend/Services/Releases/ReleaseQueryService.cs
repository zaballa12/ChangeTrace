using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Releases;

public interface IReleaseQueryService
{
    Task<PagedResult<ReleaseListItemResponse>> ListAsync(ListReleasesRequest request, CancellationToken cancellationToken);

    Task<ReleaseDetailResponse> GetAsync(int id, CancellationToken cancellationToken);

    Task<UnreleasedSummaryResponse> GetUnreleasedAsync(int repositoryId, CancellationToken cancellationToken);

    Task<List<Release>> ListRecentAsync(int repositoryId, int limit, CancellationToken cancellationToken);
}

/// <summary>
/// Consultas das telas de release. As contagens sao feitas no banco, dentro da consulta,
/// a partir dos commits vinculados (Commit.ReleaseId): nada disso fica gravado na release.
/// </summary>
public sealed class ReleaseQueryService : IReleaseQueryService
{
    private const int MaxPageSize = 100;
    private const int TopItems = 5;

    private readonly AppDbContext _db;

    public ReleaseQueryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<ReleaseListItemResponse>> ListAsync(
        ListReleasesRequest request, CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);

        var query = _db.Releases.AsNoTracking();

        if (request.RepositoryId != null)
        {
            query = query.Where(x => x.RepositoryId == request.RepositoryId);
        }

        if (request.Status != null)
        {
            query = query.Where(x => x.Status == request.Status);
        }

        if (request.From != null)
        {
            query = query.Where(x => x.PublishedAt >= request.From);
        }

        if (request.To != null)
        {
            query = query.Where(x => x.PublishedAt <= request.To);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            // ILike: busca sem diferenciar maiuscula de minuscula, no Postgres
            var pattern = $"%{request.Search.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.TagName, pattern)
                                     || (x.Title != null && EF.Functions.ILike(x.Title, pattern)));
        }

        var totalItems = await query.CountAsync(cancellationToken);

        var items = await Sort(query, request.SortBy, request.SortDesc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ReleaseListItemResponse(
                x.Id,
                x.TagName,
                x.Title,
                x.Status,
                x.IsPrerelease,
                x.CreatedAt,
                x.PublishedAt,
                x.Commits.Count,
                x.Commits.Count(c => c.Analysis != null && c.Analysis.ChangeType == ChangeType.Feature),
                x.Commits.Count(c => c.Analysis != null && c.Analysis.ChangeType == ChangeType.Improvement),
                x.Commits.Count(c => c.Analysis != null && c.Analysis.ChangeType == ChangeType.Fix),
                x.Commits.Count(c => c.Status == CommitStatus.Pending || c.Status == CommitStatus.Processing),
                x.Commits.Count(c => c.Status != CommitStatus.Analyzed && c.Status != CommitStatus.Skipped),
                x.ContentStatus,
                x.ParentReleaseId,
                x.Parent != null ? x.Parent.TagName : null))
            .ToListAsync(cancellationToken);

        return new PagedResult<ReleaseListItemResponse>(items, page, pageSize, totalItems);
    }

    // coluna desconhecida ou vazia cai na ordem padrao: Draft = 0 vem antes de Published = 1,
    // rascunhos no topo e depois as mais recentes. O Id no final desempata a paginacao
    private static IQueryable<Release> Sort(IQueryable<Release> query, string? sortBy, bool desc)
    {
        IOrderedQueryable<Release> ordered;

        switch (sortBy)
        {
            case "version":
                // a tag nao ordena como texto (2.26.10 viria antes de 2.26.9): usa a ordem em que as versoes sairam
                ordered = desc
                    ? query.OrderByDescending(x => x.PublishedAt ?? x.CreatedAt)
                    : query.OrderBy(x => x.PublishedAt ?? x.CreatedAt);
                break;
            case "title":
                ordered = desc ? query.OrderByDescending(x => x.Title) : query.OrderBy(x => x.Title);
                break;
            case "status":
                ordered = desc ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status);
                break;
            case "publishedAt":
                ordered = desc ? query.OrderByDescending(x => x.PublishedAt) : query.OrderBy(x => x.PublishedAt);
                break;
            case "commits":
                ordered = desc
                    ? query.OrderByDescending(x => x.Commits.Count)
                    : query.OrderBy(x => x.Commits.Count);
                break;
            case "features":
                ordered = SortByChangeType(query, ChangeType.Feature, desc);
                break;
            case "improvements":
                ordered = SortByChangeType(query, ChangeType.Improvement, desc);
                break;
            case "fixes":
                ordered = SortByChangeType(query, ChangeType.Fix, desc);
                break;
            default:
                return query
                    .OrderBy(x => x.Status)
                    .ThenByDescending(x => x.PublishedAt)
                    .ThenByDescending(x => x.CreatedAt)
                    .ThenByDescending(x => x.Id);
        }

        return ordered.ThenByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id);
    }

    private static IOrderedQueryable<Release> SortByChangeType(IQueryable<Release> query, ChangeType changeType, bool desc)
    {
        if (desc)
        {
            return query.OrderByDescending(
                x => x.Commits.Count(c => c.Analysis != null && c.Analysis.ChangeType == changeType));
        }

        return query.OrderBy(x => x.Commits.Count(c => c.Analysis != null && c.Analysis.ChangeType == changeType));
    }

    public async Task<ReleaseDetailResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var release = await _db.Releases
            .AsNoTracking()
            .Include(x => x.Repository)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (release == null || release.Repository == null)
        {
            throw new NotFoundException($"Release {id} não encontrada.");
        }

        string? gitHubUrl = null;

        if (release.Status == ReleaseStatus.Published)
        {
            gitHubUrl = $"https://github.com/{release.Repository.FullName}/releases/tag/{Uri.EscapeDataString(release.TagName)}";
        }

        var summary = await BuildSummaryAsync(release.Id, release.PublishedAt, cancellationToken);
        var commits = await ListCommitsAsync(release.Id, cancellationToken);
        var hotfixes = await ListHotfixesAsync(release.Id, cancellationToken);

        return new ReleaseDetailResponse(
            release.Id,
            release.Repository.FullName,
            release.TagName,
            release.Target,
            release.Title,
            release.Notes,
            release.Status,
            release.IsPrerelease,
            release.AuthorLogin,
            release.CreatedAt,
            release.PublishedAt,
            gitHubUrl,
            release.ParentReleaseId,
            hotfixes,
            summary,
            commits);
    }

    private async Task<List<ReleaseHotfixResponse>> ListHotfixesAsync(int releaseId, CancellationToken cancellationToken)
    {
        return await _db.Releases
            .AsNoTracking()
            .Where(x => x.ParentReleaseId == releaseId)
            .OrderBy(x => x.PublishedAt ?? x.CreatedAt)
            .Select(x => new ReleaseHotfixResponse(
                x.Id,
                x.TagName,
                x.Status,
                x.PublishedAt,
                x.Commits.Count,
                x.Commits.Count(c => c.Analysis != null && c.Analysis.ChangeType == ChangeType.Fix)))
            .ToListAsync(cancellationToken);
    }

    // as versoes mais novas primeiro; o rascunho, que ainda nao foi publicado, vem na frente
    public async Task<List<Release>> ListRecentAsync(int repositoryId, int limit, CancellationToken cancellationToken)
    {
        return await _db.Releases
            .AsNoTracking()
            .Where(x => x.RepositoryId == repositoryId)
            .OrderByDescending(x => x.PublishedAt ?? x.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<UnreleasedSummaryResponse> GetUnreleasedAsync(
        int repositoryId, CancellationToken cancellationToken)
    {
        var commits = _db.Commits
            .AsNoTracking()
            .Where(x => x.RepositoryId == repositoryId
                        && (x.ReleaseId == null || x.Release!.Status == ReleaseStatus.Draft));

        // uma ida ao banco so, com todas as contagens
        var totais = await commits
            .GroupBy(x => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Features = g.Count(c => c.Analysis != null && c.Analysis.ChangeType == ChangeType.Feature),
                Improvements = g.Count(c => c.Analysis != null && c.Analysis.ChangeType == ChangeType.Improvement),
                Fixes = g.Count(c => c.Analysis != null && c.Analysis.ChangeType == ChangeType.Fix),
                Pending = g.Count(c => c.Status == CommitStatus.Pending || c.Status == CommitStatus.Processing),
                NotAnalyzed = g.Count(c => c.Status == CommitStatus.NotAnalyzed),
                Latest = g.Max(c => (DateTime?)c.CommitTimestamp)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (totais == null)
        {
            return new UnreleasedSummaryResponse(0, 0, 0, 0, 0, 0, null);
        }

        return new UnreleasedSummaryResponse(
            totais.Total,
            totais.Features,
            totais.Improvements,
            totais.Fixes,
            totais.Pending,
            totais.NotAnalyzed,
            totais.Latest);
    }

    private async Task<ReleaseSummaryResponse> BuildSummaryAsync(
        int releaseId, DateTime? publishedAt, CancellationToken cancellationToken)
    {
        var commits = _db.Commits.AsNoTracking().Where(x => x.ReleaseId == releaseId);

        var totais = await commits
            .GroupBy(x => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Analyzed = g.Count(c => c.Status == CommitStatus.Analyzed),
                Pending = g.Count(c => c.Status == CommitStatus.Pending || c.Status == CommitStatus.Processing),
                Failed = g.Count(c => c.Status == CommitStatus.Failed),
                NotAnalyzed = g.Count(c => c.Status == CommitStatus.NotAnalyzed),
                First = g.Min(c => (DateTime?)c.CommitTimestamp)
            })
            .FirstOrDefaultAsync(cancellationToken);

        // agrupa nas tabelas de analise e modulos: o EF nao traduz GroupBy sobre navegacao
        var byChangeType = await _db.CommitAnalyses
            .AsNoTracking()
            .Where(a => a.Commit!.ReleaseId == releaseId)
            .GroupBy(a => a.ChangeType)
            .Select(g => new CountByChangeTypeResponse(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        var byCriticality = await _db.CommitAnalyses
            .AsNoTracking()
            .Where(a => a.Commit!.ReleaseId == releaseId)
            .GroupBy(a => a.Criticality)
            .Select(g => new CountByCriticalityResponse(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        // o tipo anonimo e ordenavel no SQL; o record so depois de materializar
        var modules = await _db.CommitModules
            .AsNoTracking()
            .Where(m => m.CommitAnalysis!.Commit!.ReleaseId == releaseId)
            .GroupBy(m => m.ModuleName)
            .Select(g => new { Chave = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .Take(TopItems)
            .ToListAsync(cancellationToken);

        var authors = await commits
            .Where(x => x.AuthorName != null)
            .GroupBy(x => x.AuthorName!)
            .Select(g => new { Chave = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .Take(TopItems)
            .ToListAsync(cancellationToken);

        var topModules = new List<CountByModuleResponse>();

        foreach (var module in modules)
        {
            topModules.Add(new CountByModuleResponse(module.Chave, module.Total));
        }

        var topAuthors = new List<CountByAuthorResponse>();

        foreach (var author in authors)
        {
            topAuthors.Add(new CountByAuthorResponse(author.Chave, author.Total));
        }

        var tiposOrdenados = byChangeType.OrderByDescending(x => x.Count).ToList();
        var criticidadesOrdenadas = byCriticality.OrderBy(x => x.Criticality).ToList();

        // release sem commits: o GroupBy nao devolve linha
        if (totais == null)
        {
            return new ReleaseSummaryResponse(
                0, 0, 0, 0, 0, null, null,
                tiposOrdenados, criticidadesOrdenadas, topModules, topAuthors);
        }

        // tempo de ciclo: do commit mais antigo ate a publicacao; rascunho conta ate agora
        double? cycleTimeDays = null;

        if (totais.First != null)
        {
            var fim = DateTime.UtcNow;

            if (publishedAt != null)
            {
                fim = publishedAt.Value;
            }

            cycleTimeDays = (fim - totais.First.Value).TotalDays;
        }

        return new ReleaseSummaryResponse(
            totais.Total,
            totais.Analyzed,
            totais.Pending,
            totais.Failed,
            totais.NotAnalyzed,
            totais.First,
            cycleTimeDays,
            tiposOrdenados,
            criticidadesOrdenadas,
            topModules,
            topAuthors);
    }

    private async Task<IReadOnlyList<ReleaseCommitResponse>> ListCommitsAsync(
        int releaseId, CancellationToken cancellationToken)
    {
        return await _db.Commits
            .AsNoTracking()
            .Where(x => x.ReleaseId == releaseId)
            .OrderByDescending(x => x.CommitTimestamp)
            .Select(x => new ReleaseCommitResponse(
                x.Id,
                x.CommitSha,
                x.Message,
                x.AuthorName,
                x.CommitTimestamp,
                x.Status,
                x.Analysis != null ? x.Analysis.ChangeType : null,
                x.Analysis != null ? x.Analysis.Criticality : null,
                x.Analysis != null ? x.Analysis.Summary : null))
            .ToListAsync(cancellationToken);
    }
}
