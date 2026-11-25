using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.AI;
using ChangeTrace.Api.Integrations.AI.Contracts;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Releases;

public interface IReleaseContentService
{
    Task<ReleaseContentResponse> GetAsync(int releaseId, CancellationToken cancellationToken);

    Task QueueGenerationAsync(int releaseId, CancellationToken cancellationToken);

    Task GenerateAsync(int releaseId, CancellationToken cancellationToken);

    Task UpdateItemAsync(
        int releaseId, int itemId, UpdateReleaseContentItemRequest request, CancellationToken cancellationToken);
}

public sealed class ReleaseContentService : IReleaseContentService
{
    private const int MaxTitleLength = 300;

    private readonly AppDbContext _db;
    private readonly IAIProviderFactory _aiProviderFactory;
    private readonly ILogger<ReleaseContentService> _logger;

    public ReleaseContentService(
        AppDbContext db,
        IAIProviderFactory aiProviderFactory,
        ILogger<ReleaseContentService> logger)
    {
        _db = db;
        _aiProviderFactory = aiProviderFactory;
        _logger = logger;
    }

    public async Task<ReleaseContentResponse> GetAsync(int releaseId, CancellationToken cancellationToken)
    {
        var release = await FindReleaseAsync(releaseId, cancellationToken);
        var items = await ListItemsAsync(release.Id, cancellationToken);
        var attentionCommits = await ListAttentionCommitsAsync(release.Id, cancellationToken);

        return new ReleaseContentResponse(
            release.TagName,
            release.ContentStatus,
            release.ContentError,
            release.ContentGeneratedAt,
            items,
            attentionCommits);
    }

    // Just queue the generation of release content, it does not generate it yet. The worker will pick it up later.
    public async Task QueueGenerationAsync(int releaseId, CancellationToken cancellationToken)
    {
        var release = await FindReleaseAsync(releaseId, cancellationToken);
        var releaseCommits = QueryCommits(release);
        var commitCount = await releaseCommits.CountAsync(cancellationToken);

        if (commitCount == 0)
        {
            throw new BusinessException("Esta release não tem commits para gerar o conteúdo.");
        }

        var hasUnanalyzedCommits = await HasUnanalyzedCommitsAsync(releaseCommits, cancellationToken);

        if (hasUnanalyzedCommits)
        {
            throw new BusinessException("Todos os commits precisam estar analisados para gerar o conteúdo.");
        }

        if (release.ContentStatus == ReleaseContentStatus.Pending || release.ContentStatus == ReleaseContentStatus.Processing)
        {
            throw new ConflictException("A geração do conteúdo desta versão já está em andamento.");
        }

        // gerar de novo substitui o conteudo anterior
        await DeleteItemsAsync(release, cancellationToken);

        release.ContentStatus = ReleaseContentStatus.Pending;
        release.ContentError = null;
        release.ContentGeneratedAt = null;

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Conteudo da release {Tag} de {Repository} pedido ({Count} commits)",
            release.TagName, release.Repository!.FullName, commitCount);
    }

    // Generate the release content using the AI provider and save it to the database
    // This method is called by the worker when it picks up a pending release content generation request
    public async Task GenerateAsync(int releaseId, CancellationToken cancellationToken)
    {
        var release = await FindReleaseAsync(releaseId, cancellationToken);
        var repository = release.Repository!;
        var settings = repository.Settings!;

        var releaseCommits = QueryCommits(release);
        var commits = await ListAnalyzedCommitsAsync(releaseCommits, cancellationToken);

        if (commits.Count == 0)
        {
            throw new BusinessException("Esta release não tem commits analisados para gerar o conteúdo.");
        }

        var input = BuildInput(repository, release, commits);
        var ai = _aiProviderFactory.Get(settings.AiProvider);
        var result = await ai.GenerateReleaseContentAsync(input, cancellationToken);

        var items = BuildItems(result, commits);

        foreach (var item in items)
        {
            release.ContentItems.Add(item);
        }

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Conteudo da release {Tag} de {Repository} gerado: {Items} item(ns) de {Commits} commit(s)",
            release.TagName, repository.FullName, items.Count, commits.Count);
    }

    // Build the input for the AI provider based on the repository, release, and commits
    private static ReleaseContentInput BuildInput(Repository repository, Release release, IReadOnlyList<Commit> commits)
    {
        string? systemSummary = null;
        string? additionalInstructions = null;
        var modules = new List<ReleaseContentInputModule>();

        
        if (repository.Context != null)
        {
            systemSummary = repository.Context.Summary;
            additionalInstructions = repository.Context.AdditionalInstructions;

            foreach (var module in repository.Context.Modules)
            {
                modules.Add(new ReleaseContentInputModule
                {
                    Name = module.Name,
                    Description = module.Description
                });
            }
        }

        var inputCommits = new List<ReleaseContentInputCommit>();

        foreach (var commit in commits)
        {
            var analysis = commit.Analysis!;
            var commitModules = new List<string>();

            foreach (var module in analysis.Modules)
            {
                commitModules.Add(module.ModuleName);
            }

            inputCommits.Add(new ReleaseContentInputCommit
            {
                Id = commit.Id,
                Message = commit.Message,
                AuthorName = commit.AuthorName,
                CommitTimestamp = commit.CommitTimestamp,
                ChangeType = analysis.ChangeType,
                Criticality = analysis.Criticality,
                Summary = analysis.Summary,
                UserChanges = analysis.UserChanges,
                AttentionPoints = analysis.AttentionPoints,
                Location = analysis.Location,
                Modules = commitModules
            });
        }

        return new ReleaseContentInput
        {
            RepositoryFullName = repository.FullName,
            TagName = release.TagName,
            SystemSummary = systemSummary,
            Modules = modules,
            AdditionalInstructions = additionalInstructions,
            Commits = inputCommits
        };
    }

    private static List<ReleaseContentItem> BuildItems(ReleaseContentResult result, IReadOnlyList<Commit> commits)
    {
        var releaseCommitIds = new HashSet<int>();

        foreach (var commit in commits)
        {
            releaseCommitIds.Add(commit.Id);
        }

        var usedCommitIds = new HashSet<int>();
        var items = new List<ReleaseContentItem>();

        foreach (var resultItem in result.Items)
        {
            var item = new ReleaseContentItem
            {
                Section = resultItem.Section,
                Audience = resultItem.Audience,
                Module = resultItem.Module,
                Title = resultItem.Title,
                CustomerText = resultItem.CustomerText,
                TechnicalText = resultItem.TechnicalText ?? string.Empty,
                IsHighlight = resultItem.IsHighlight
            };

            foreach (var commitId in resultItem.CommitIds)
            {
                if (!releaseCommitIds.Contains(commitId) || usedCommitIds.Contains(commitId))
                {
                    continue;
                }

                usedCommitIds.Add(commitId);
                item.Commits.Add(new ReleaseContentItemCommit { CommitId = commitId });
            }

            if (item.Commits.Count == 0)
            {
                continue;
            }

            if (item.Audience == ReleaseContentAudience.Customer && string.IsNullOrWhiteSpace(item.CustomerText))
            {
                item.Audience = ReleaseContentAudience.Internal;
            }

            item.Position = items.Count;
            items.Add(item);
        }

        // commit que a IA deixou de fora vira um item interno, pra nada sumir do conteudo
        foreach (var commit in commits)
        {
            if (usedCommitIds.Contains(commit.Id))
            {
                continue;
            }

            var title = commit.Message.Split('\n')[0].Trim();

            if (title.Length > MaxTitleLength)
            {
                title = title.Substring(0, MaxTitleLength);
            }

            var item = new ReleaseContentItem
            {
                Section = ReleaseContentSection.Internal,
                Audience = ReleaseContentAudience.Internal,
                Title = title,
                CustomerText = commit.Analysis!.Summary,
                TechnicalText = string.Empty,
                Position = items.Count
            };

            item.Commits.Add(new ReleaseContentItemCommit { CommitId = commit.Id });
            items.Add(item);
        }

        // secao e depois a ordem da IA, igual a tela
        var number = 1;

        foreach (var item in items.OrderBy(x => x.Section).ThenBy(x => x.Position))
        {
            item.Number = number;
            number++;
        }

        return items;
    }

    private IQueryable<Commit> QueryCommits(Release release)
    {
        return _db.Commits.Where(x => x.ReleaseId == release.Id);
    }

    private static async Task<List<Commit>> ListAnalyzedCommitsAsync(
        IQueryable<Commit> releaseCommits, CancellationToken cancellationToken)
    {
        return await releaseCommits
            .Include(x => x.Analysis!).ThenInclude(x => x.Modules)
            .Where(x => x.Analysis != null)
            .OrderBy(x => x.CommitTimestamp)
            .ToListAsync(cancellationToken);
    }

    // o que a pessoa ajusta na tela depois de gerado; gerar de novo apaga os itens e as edicoes
    public async Task UpdateItemAsync(
        int releaseId, int itemId, UpdateReleaseContentItemRequest request, CancellationToken cancellationToken)
    {
        var item = await FindItemAsync(releaseId, itemId, cancellationToken);

        item.Title = request.Title;
        item.CustomerText = request.Description;
        item.IsHighlight = request.IsHighlight;

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<ReleaseContentItem> FindItemAsync(
        int releaseId, int itemId, CancellationToken cancellationToken)
    {
        var item = await _db.ReleaseContentItems
            .FirstOrDefaultAsync(x => x.Id == itemId && x.ReleaseId == releaseId, cancellationToken);

        if (item == null)
        {
            throw new NotFoundException($"Item {itemId} do conteúdo não encontrado.");
        }

        return item;
    }

    private async Task<Release> FindReleaseAsync(int releaseId, CancellationToken cancellationToken)
    {
        var release = await _db.Releases
            .Include(x => x.Repository!).ThenInclude(x => x.Settings)
            .Include(x => x.Repository!).ThenInclude(x => x.Context!).ThenInclude(x => x.Modules)
            .FirstOrDefaultAsync(x => x.Id == releaseId, cancellationToken);

        if (release == null || release.Repository == null || release.Repository.Settings == null)
        {
            throw new NotFoundException($"Release {releaseId} não encontrada.");
        }

        return release;
    }

    private static async Task<bool> HasUnanalyzedCommitsAsync(
        IQueryable<Commit> releaseCommits, CancellationToken cancellationToken)
    {
        return await releaseCommits.AnyAsync(
            x => x.Status != CommitStatus.Analyzed && x.Status != CommitStatus.Skipped,
            cancellationToken);
    }

    private async Task<List<ReleaseContentItemResponse>> ListItemsAsync(int releaseId, CancellationToken cancellationToken)
    {
        return await _db.ReleaseContentItems
            .AsNoTracking()
            .Where(x => x.ReleaseId == releaseId)
            .OrderBy(x => x.Position)
            .Select(x => new ReleaseContentItemResponse(
                x.Id,
                x.Number,
                x.Section,
                x.Audience,
                x.Module,
                x.Title,
                x.CustomerText,
                x.TechnicalText,
                x.IsHighlight,
                x.Commits
                    .OrderBy(c => c.Commit!.CommitTimestamp)
                    .Select(c => new ReleaseContentItemCommitResponse(
                        c.CommitId,
                        c.Commit!.CommitSha,
                        c.Commit.Message,
                        c.Commit.Tickets))
                    .ToList()))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<ReleaseContentAttentionCommitResponse>> ListAttentionCommitsAsync(
        int releaseId, CancellationToken cancellationToken)
    {
        // pelos commits do conteudo, e nao pelo ReleaseId: o rascunho nao tem commits vinculados
        return await _db.Commits
            .AsNoTracking()
            .Where(x => _db.ReleaseContentItemCommits.Any(
                            i => i.CommitId == x.Id && i.ReleaseContentItem!.ReleaseId == releaseId)
                        && x.Analysis != null
                        && (x.Analysis.ChangesDatabase == true
                            || x.Analysis.ChangesApi == true
                            || x.Analysis.ChangesConfig == true
                            || x.Analysis.AddsDependency == true))
            .OrderBy(x => x.CommitTimestamp)
            .Select(x => new ReleaseContentAttentionCommitResponse(
                x.Id,
                x.CommitSha,
                x.Message,
                x.Analysis!.ChangesDatabase == true,
                x.Analysis.ChangesApi == true,
                x.Analysis.ChangesConfig == true,
                x.Analysis.AddsDependency == true))
            .ToListAsync(cancellationToken);
    }

    private async Task DeleteItemsAsync(Release release, CancellationToken cancellationToken)
    {
        await _db.ReleaseContentItems
            .Where(x => x.ReleaseId == release.Id)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
