using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.AI.Contracts;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Commits;

public interface ICommitService
{
    Task<PagedResult<CommitListItemResponse>> ListAsync(
        ListCommitsRequest request, CancellationToken cancellationToken);

    Task<CommitDetailResponse> GetAsync(int id, CancellationToken cancellationToken);

    Task<List<CommitAnalysis>> ListAnalysesSinceAsync(
        int repositoryId, DateTime? since, int limit, CancellationToken cancellationToken);

    Task<List<CommitAnalysis>> ListAnalysesWithoutEmbeddingAsync(int limit, CancellationToken cancellationToken);

    Task<List<CommitAnalysis>> ListAnalysesForHistoryAsync(
        int repositoryId, HistoryFilter filter, Vector? subject, int limit, CancellationToken cancellationToken);

    Task CreateFromHistoryAsync(
        Repository repository, IReadOnlyList<GitHubCommitListItem> githubCommits, CancellationToken cancellationToken);

    Task<int> CreateFromPushAsync(
        Repository repository, int pushEventId, IReadOnlyList<PushCommitDto> pushCommits, int? releaseId,
        CancellationToken cancellationToken);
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

    // analises que ainda nao tem vetor, com o commit e os modulos pra montar o texto.
    // Com tracking: quem chama grava o vetor e salva
    public async Task<List<CommitAnalysis>> ListAnalysesWithoutEmbeddingAsync(
        int limit, CancellationToken cancellationToken)
    {
        return await _db.CommitAnalyses
            .Include(x => x.Commit)
            .Include(x => x.Modules)
            .Where(x => x.Embedding == null)
            .OrderBy(x => x.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    // analises pro "pergunte ao historico": os filtros cortam, o assunto ordena (as mais
    // proximas primeiro). Sem assunto, as mais recentes
    public async Task<List<CommitAnalysis>> ListAnalysesForHistoryAsync(
        int repositoryId, HistoryFilter filter, Vector? subject, int limit, CancellationToken cancellationToken)
    {
        IQueryable<CommitAnalysis> query = _db.CommitAnalyses
            .AsNoTracking()
            .Include(x => x.Commit!).ThenInclude(x => x.Release)
            .Include(x => x.Modules)
            .Where(x => x.Commit!.RepositoryId == repositoryId);

        if (!string.IsNullOrWhiteSpace(filter.Module))
        {
            query = query.Where(x => x.Modules.Any(m => m.ModuleName == filter.Module));
        }

        if (filter.FromUtc != null)
        {
            query = query.Where(x => x.Commit!.CommitTimestamp >= filter.FromUtc);
        }

        if (filter.ToUtcExclusive != null)
        {
            query = query.Where(x => x.Commit!.CommitTimestamp < filter.ToUtcExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.ReleaseTag))
        {
            query = query.Where(x => x.Commit!.Release!.TagName == filter.ReleaseTag);
        }

        if (filter.ChangeType != null)
        {
            query = query.Where(x => x.ChangeType == filter.ChangeType);
        }

        if (filter.MinCriticality != null)
        {
            query = query.Where(x => x.Criticality >= filter.MinCriticality);
        }

        if (subject != null)
        {
            query = query
                .Where(x => x.Embedding != null)
                .OrderBy(x => x.Embedding!.CosineDistance(subject));
        }
        else
        {
            query = query.OrderByDescending(x => x.Commit!.CommitTimestamp);
        }

        return await query.Take(limit).ToListAsync(cancellationToken);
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

    // importacao do historico: tudo entra como "nao analisado". Merge e commit que ja esta
    // no banco (veio pelo webhook) ficam de fora
    public async Task CreateFromHistoryAsync(
        Repository repository, IReadOnlyList<GitHubCommitListItem> githubCommits, CancellationToken cancellationToken)
    {
        var existingShas = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id)
            .Select(x => x.CommitSha)
            .ToListAsync(cancellationToken);

        var existing = new HashSet<string>(existingShas);

        foreach (var githubCommit in githubCommits)
        {
            if (githubCommit.IsMerge() || existing.Contains(githubCommit.Sha))
            {
                continue;
            }

            var commit = new Commit
            {
                RepositoryId = repository.Id,
                Status = CommitStatus.NotAnalyzed,
                CommitSha = githubCommit.Sha,
                Message = githubCommit.Commit.Message,
                Tickets = CommitTickets.Extract(githubCommit.Commit.Message),
                CommitUrl = githubCommit.HtmlUrl,
                CreatedAt = DateTime.UtcNow
            };

            var author = githubCommit.Commit.Author;

            if (author != null)
            {
                commit.AuthorName = author.Name;
                commit.AuthorEmail = author.Email;
                commit.CommitTimestamp = author.Date.UtcDateTime;
            }

            _db.Commits.Add(commit);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    // webhook de push: devolve quantos commits entraram na fila. releaseId e o rascunho aberto,
    // se houver. Commit que ja esta no banco (reentrega do webhook, force push, importacao
    // do historico) fica de fora
    public async Task<int> CreateFromPushAsync(
        Repository repository, int pushEventId, IReadOnlyList<PushCommitDto> pushCommits, int? releaseId,
        CancellationToken cancellationToken)
    {
        var receivedShas = pushCommits.Select(x => x.Id).ToList();
        var existingShas = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id && receivedShas.Contains(x.CommitSha))
            .Select(x => x.CommitSha)
            .ToListAsync(cancellationToken);

        var created = 0;

        foreach (var pushCommit in pushCommits.DistinctBy(x => x.Id))
        {
            if (existingShas.Contains(pushCommit.Id))
            {
                continue;
            }

            _db.Commits.Add(new Commit
            {
                RepositoryId = repository.Id,
                PushEventId = pushEventId,
                CommitSha = pushCommit.Id,
                Message = pushCommit.Message,
                Tickets = CommitTickets.Extract(pushCommit.Message),
                AuthorName = pushCommit.Author?.Name,
                AuthorEmail = pushCommit.Author?.Email,
                CommitTimestamp = pushCommit.Timestamp.UtcDateTime,
                CommitUrl = pushCommit.Url,
                CreatedAt = DateTime.UtcNow,
                ReleaseId = releaseId
            });

            created++;
        }

        await _db.SaveChangesAsync(cancellationToken);

        return created;
    }
}
