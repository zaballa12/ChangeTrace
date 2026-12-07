using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.AI.Contracts;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Decisions;

public interface IDecisionService
{
    Task<IReadOnlyList<DecisionResponse>> ListAsync(int repositoryId, CancellationToken cancellationToken);

    Task<List<Decision>> ListWithoutEmbeddingAsync(int limit, CancellationToken cancellationToken);

    Task<List<Decision>> ListForHistoryAsync(
        int repositoryId, HistoryFilter filter, Vector? subject, int limit, CancellationToken cancellationToken);

    Task<DecisionResponse> CreateAsync(
        int repositoryId, SaveDecisionRequest request, CancellationToken cancellationToken);

    Task CreateFromCommitAsync(Commit commit, string title, string? module, CancellationToken cancellationToken);

    Task<DecisionResponse> UpdateAsync(int id, SaveDecisionRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(int id, CancellationToken cancellationToken);
}

public sealed class DecisionService : IDecisionService
{
    private readonly AppDbContext _db;

    public DecisionService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DecisionResponse>> ListAsync(
        int repositoryId, CancellationToken cancellationToken)
    {
        return await _db.Decisions
            .AsNoTracking()
            .Where(x => x.RepositoryId == repositoryId)
            .OrderByDescending(x => x.DecidedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => new DecisionResponse(
                x.Id,
                x.DecidedAt,
                x.Title,
                x.Description,
                x.Module,
                x.CommitId,
                x.Commit != null ? x.Commit.CommitSha : null,
                x.Commit != null && x.Commit.Release != null ? x.Commit.Release.TagName : null))
            .ToListAsync(cancellationToken);
    }

    // decisoes que ainda nao tem vetor. Com tracking: quem chama grava o vetor e salva
    public async Task<List<Decision>> ListWithoutEmbeddingAsync(int limit, CancellationToken cancellationToken)
    {
        return await _db.Decisions
            .Where(x => x.Embedding == null)
            .OrderBy(x => x.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    // decisoes pro "pergunte ao historico": os filtros cortam, o assunto ordena (as mais
    // proximas primeiro). Sem assunto, as mais recentes. Filtro de versao so pega as que vieram de commit
    public async Task<List<Decision>> ListForHistoryAsync(
        int repositoryId, HistoryFilter filter, Vector? subject, int limit, CancellationToken cancellationToken)
    {
        IQueryable<Decision> query = _db.Decisions
            .AsNoTracking()
            .Include(x => x.Commit!).ThenInclude(x => x.Release)
            .Where(x => x.RepositoryId == repositoryId);

        if (!string.IsNullOrWhiteSpace(filter.Module))
        {
            query = query.Where(x => x.Module == filter.Module);
        }

        if (filter.FromUtc != null)
        {
            query = query.Where(x => x.DecidedAt >= filter.FromUtc);
        }

        if (filter.ToUtcExclusive != null)
        {
            query = query.Where(x => x.DecidedAt < filter.ToUtcExclusive);
        }

        if (!string.IsNullOrWhiteSpace(filter.ReleaseTag))
        {
            query = query.Where(x => x.Commit!.Release!.TagName == filter.ReleaseTag);
        }

        if (subject != null)
        {
            query = query
                .Where(x => x.Embedding != null)
                .OrderBy(x => x.Embedding!.CosineDistance(subject));
        }
        else
        {
            query = query.OrderByDescending(x => x.DecidedAt);
        }

        return await query.Take(limit).ToListAsync(cancellationToken);
    }

    public async Task<DecisionResponse> CreateAsync(
        int repositoryId, SaveDecisionRequest request, CancellationToken cancellationToken)
    {
        var repositoryExists = await _db.Repositories.AnyAsync(x => x.Id == repositoryId, cancellationToken);

        if (!repositoryExists)
        {
            throw new NotFoundException($"Repositório {repositoryId} não encontrado.");
        }

        var decision = new Decision
        {
            RepositoryId = repositoryId,
            DecidedAt = request.DecidedAt.ToUniversalTime(),
            Title = request.Title,
            Description = request.Description,
            Module = request.Module,
            CreatedAt = DateTime.UtcNow
        };

        _db.Decisions.Add(decision);
        await _db.SaveChangesAsync(cancellationToken);

        return new DecisionResponse(
            decision.Id, decision.DecidedAt, decision.Title, decision.Description, decision.Module, null, null, null);
    }

    // decisao que a IA achou na analise do commit. Nao salva: vai pro banco junto com a analise,
    // no SaveChanges de quem chamou. Se o commit ja tem uma (reanalise), fica a que esta la,
    // que pode ter sido editada na tela
    public async Task CreateFromCommitAsync(
        Commit commit, string title, string? module, CancellationToken cancellationToken)
    {
        var hasDecision = await _db.Decisions.AnyAsync(x => x.CommitId == commit.Id, cancellationToken);

        if (hasDecision)
        {
            return;
        }

        _db.Decisions.Add(new Decision
        {
            RepositoryId = commit.RepositoryId,
            CommitId = commit.Id,
            DecidedAt = commit.CommitTimestamp,
            Title = title,
            Module = module,
            CreatedAt = DateTime.UtcNow
        });
    }

    public async Task<DecisionResponse> UpdateAsync(
        int id, SaveDecisionRequest request, CancellationToken cancellationToken)
    {
        var decision = await FindAsync(id, cancellationToken);

        decision.DecidedAt = request.DecidedAt.ToUniversalTime();
        decision.Title = request.Title;
        decision.Description = request.Description;
        decision.Module = request.Module;
        // o texto mudou: o vetor e gerado de novo pelo worker
        decision.Embedding = null;

        await _db.SaveChangesAsync(cancellationToken);

        string? commitSha = null;
        string? releaseTag = null;

        if (decision.Commit != null)
        {
            commitSha = decision.Commit.CommitSha;
            releaseTag = decision.Commit.Release?.TagName;
        }

        return new DecisionResponse(
            decision.Id,
            decision.DecidedAt,
            decision.Title,
            decision.Description,
            decision.Module,
            decision.CommitId,
            commitSha,
            releaseTag);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var decision = await FindAsync(id, cancellationToken);

        _db.Decisions.Remove(decision);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Decision> FindAsync(int id, CancellationToken cancellationToken)
    {
        var decision = await _db.Decisions
            .Include(x => x.Commit!).ThenInclude(x => x.Release)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (decision == null)
        {
            throw new NotFoundException($"Decisão {id} não encontrada.");
        }

        return decision;
    }
}
