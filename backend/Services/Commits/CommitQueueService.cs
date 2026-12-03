using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Commits;

public interface ICommitQueueService
{
    /// <summary>
    /// Manda o commit pra fila, mesmo que ja tenha sido analisado: a analise nova substitui a antiga.
    /// Aceita tambem o que esta "analisando": destrava o commit que ficou preso quando o backend parou no meio.
    /// </summary>
    Task QueueCommitAsync(int commitId, CancellationToken cancellationToken);

    Task<int> QueueReleaseAsync(int releaseId, CancellationToken cancellationToken);

    Task<int> QueueUnreleasedAsync(int repositoryId, CancellationToken cancellationToken);
}

/// <summary>
/// Analise sob demanda: so muda o status pra Pending. Quem analisa e o CommitQueueWorker,
/// como os commits que chegam pelo webhook.
/// </summary>
public sealed class CommitQueueService : ICommitQueueService
{
    private readonly AppDbContext _db;

    public CommitQueueService(AppDbContext db)
    {
        _db = db;
    }

    public async Task QueueCommitAsync(int commitId, CancellationToken cancellationToken)
    {
        var commit = await _db.Commits.FirstOrDefaultAsync(x => x.Id == commitId, cancellationToken);

        if (commit == null)
        {
            throw new NotFoundException($"Commit {commitId} não encontrado.");
        }

        commit.Status = CommitStatus.Pending;
        commit.ErrorMessage = null;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> QueueReleaseAsync(int releaseId, CancellationToken cancellationToken)
    {
        return await _db.Commits
            .Where(x => x.ReleaseId == releaseId)
            .Where(x => x.Status == CommitStatus.NotAnalyzed || x.Status == CommitStatus.Failed)
            .ExecuteUpdateAsync(x => x
                .SetProperty(c => c.Status, CommitStatus.Pending)
                .SetProperty(c => c.ErrorMessage, (string?)null),
                cancellationToken);
    }

    // em desenvolvimento: solto ou no rascunho, que ainda nao saiu
    public async Task<int> QueueUnreleasedAsync(int repositoryId, CancellationToken cancellationToken)
    {
        return await _db.Commits
            .Where(x => x.RepositoryId == repositoryId && (x.ReleaseId == null || x.Release!.Status == ReleaseStatus.Draft))
            .Where(x => x.Status == CommitStatus.NotAnalyzed || x.Status == CommitStatus.Failed)
            .ExecuteUpdateAsync(x => x
                .SetProperty(c => c.Status, CommitStatus.Pending)
                .SetProperty(c => c.ErrorMessage, (string?)null),
                cancellationToken);
    }
}
