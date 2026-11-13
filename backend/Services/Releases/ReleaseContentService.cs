using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Releases;

public interface IReleaseContentService
{
    Task QueueGenerationAsync(int releaseId, CancellationToken cancellationToken);

    Task GenerateAsync(int releaseContentId, CancellationToken cancellationToken);
}

public sealed class ReleaseContentService : IReleaseContentService
{
    private readonly AppDbContext _db;
    private readonly ILogger<ReleaseContentService> _logger;

    public ReleaseContentService(AppDbContext db, ILogger<ReleaseContentService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // Add a method to queue the generation of release content
    public async Task QueueGenerationAsync(int releaseId, CancellationToken cancellationToken)
    {
        var release = await FindReleaseAsync(releaseId, cancellationToken);
        var commitCount = await CountCommitsAsync(release.Id, cancellationToken);

        if (commitCount == 0)
        {
            throw new BusinessException("Esta release não tem commits para gerar o conteúdo.");
        }

        var hasUnanalyzedCommits = await HasUnanalyzedCommitsAsync(release.Id, cancellationToken);

        if (hasUnanalyzedCommits)
        {
            throw new BusinessException("Todos os commits precisam estar analisados para gerar o conteúdo.");
        }

        var content = release.Content;

        if (content == null)
        {
            content = new ReleaseContent
            {
                ReleaseId = release.Id
            };

            _db.ReleaseContents.Add(content);
        }
        else
        {
            if (content.Status == ReleaseContentStatus.Pending || content.Status == ReleaseContentStatus.Processing)
            {
                throw new ConflictException("A geração do conteúdo desta versão já está em andamento.");
            }

            await DeleteItemsAsync(content, cancellationToken);
        }

        content.Status = ReleaseContentStatus.Pending;
        content.ErrorMessage = null;
        content.CommitCount = commitCount;
        content.Provider = null;
        content.Model = null;
        content.RequestedAt = DateTime.UtcNow;
        content.GeneratedAt = null;

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Conteudo da release {Tag} de {Repository} pedido ({Count} commits)",
            release.TagName, release.Repository!.FullName, commitCount);
    }

    public Task GenerateAsync(int releaseContentId, CancellationToken cancellationToken)
    {
        // proximo passo: juntar os commits, chamar a IA e gravar os itens
        throw new NotImplementedException("A geração do conteúdo ainda não foi implementada.");
    }

    private async Task<Release> FindReleaseAsync(int releaseId, CancellationToken cancellationToken)
    {
        var release = await _db.Releases
            .Include(x => x.Repository)
            .Include(x => x.Content)
            .FirstOrDefaultAsync(x => x.Id == releaseId, cancellationToken);

        if (release == null || release.Repository == null)
        {
            throw new NotFoundException($"Release {releaseId} não encontrada.");
        }

        return release;
    }

    private async Task<int> CountCommitsAsync(int releaseId, CancellationToken cancellationToken)
    {
        return await _db.Commits.CountAsync(x => x.ReleaseId == releaseId, cancellationToken);
    }

    private async Task<bool> HasUnanalyzedCommitsAsync(int releaseId, CancellationToken cancellationToken)
    {
        return await _db.Commits.AnyAsync(
            x => x.ReleaseId == releaseId
                 && x.Status != CommitStatus.Analyzed
                 && x.Status != CommitStatus.Skipped,
            cancellationToken);
    }

    private async Task DeleteItemsAsync(ReleaseContent content, CancellationToken cancellationToken)
    {
        await _db.ReleaseContentItems
            .Where(x => x.ReleaseContentId == content.Id)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
