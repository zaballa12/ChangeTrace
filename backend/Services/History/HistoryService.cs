using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.AI;
using ChangeTrace.Api.Integrations.AI.Contracts;
using ChangeTrace.Api.Integrations.AI.Embeddings;
using ChangeTrace.Api.Services.Commits;
using ChangeTrace.Api.Services.Decisions;
using ChangeTrace.Api.Services.Releases;
using ChangeTrace.Api.Services.Repositories;
using Pgvector;

namespace ChangeTrace.Api.Services.History;

public interface IHistoryService
{
    Task<HistoryAnswerResponse> AskAsync(int repositoryId, string question, CancellationToken cancellationToken);
}

/// <summary>
/// "Pergunte ao historico" (RAG). A IA le a pergunta e devolve os filtros; a busca hibrida
/// corta pelos filtros no SQL e ordena pelo assunto, virado vetor; a IA responde so com o
/// que a busca trouxe. Sao duas chamadas fixas, sem ferramenta: funciona igual com CLI e API.
/// </summary>
public sealed class HistoryService : IHistoryService
{
    // o que vai pra IA responder: o bastante pra cobrir o assunto sem estourar o prompt
    private const int MaxCommits = 20;
    private const int MaxDecisions = 10;

    // versoes que a IA conhece pra resolver "nessa versao"
    private const int MaxReleases = 30;

    private readonly IRepositoryService _repositoryService;
    private readonly IRepositoryContextService _contextService;
    private readonly IReleaseQueryService _releaseQueryService;
    private readonly ICommitService _commitService;
    private readonly IDecisionService _decisionService;
    private readonly IAIProviderFactory _aiProviderFactory;
    private readonly IEmbeddingProvider _embeddingProvider;

    public HistoryService(
        IRepositoryService repositoryService,
        IRepositoryContextService contextService,
        IReleaseQueryService releaseQueryService,
        ICommitService commitService,
        IDecisionService decisionService,
        IAIProviderFactory aiProviderFactory,
        IEmbeddingProvider embeddingProvider)
    {
        _repositoryService = repositoryService;
        _contextService = contextService;
        _releaseQueryService = releaseQueryService;
        _commitService = commitService;
        _decisionService = decisionService;
        _aiProviderFactory = aiProviderFactory;
        _embeddingProvider = embeddingProvider;
    }

    public async Task<HistoryAnswerResponse> AskAsync(
        int repositoryId, string question, CancellationToken cancellationToken)
    {
        var repository = await _repositoryService.GetAsync(repositoryId, cancellationToken);

        if (repository.Settings == null)
        {
            throw new BusinessException("Este repositório ainda não tem a IA configurada.");
        }

        var ai = _aiProviderFactory.Get(repository.Settings.AiProvider);
        var today = DateOnly.FromDateTime(DateTime.Now);

        var filter = await InterpretAsync(ai, repositoryId, question, today, cancellationToken);

        var subject = await EmbedSubjectAsync(filter.Subject, cancellationToken);

        var analyses = await _commitService.ListAnalysesForHistoryAsync(
            repositoryId, filter, subject, MaxCommits, cancellationToken);

        // decisao nao tem tipo nem criticidade: com esses filtros, a pergunta e so sobre commits
        var decisions = filter.ChangeType == null && filter.MinCriticality == null
            ? await _decisionService.ListForHistoryAsync(repositoryId, filter, subject, MaxDecisions, cancellationToken)
            : [];

        if (analyses.Count == 0 && decisions.Count == 0)
        {
            return new HistoryAnswerResponse(
                "Não encontrei nada no histórico para essa pergunta.", filter, [], [], [], []);
        }

        var result = await ai.AnswerHistoryQuestionAsync(
            BuildAnswerInput(question, today, analyses, decisions), cancellationToken);

        var items = result.Items.Concat(result.Others).ToList();
        var commitIds = items.SelectMany(x => x.CommitIds).ToHashSet();
        var decisionIds = items.SelectMany(x => x.DecisionIds).ToHashSet();

        // fonte e so o que a resposta usou; o resto veio por proximidade e nao entrou
        var commits = analyses
            .Where(x => commitIds.Contains(x.CommitId))
            .Select(x => new HistoryCommitSourceResponse(
                x.CommitId,
                x.Commit!.CommitSha,
                x.Commit.CommitTimestamp,
                x.Commit.Release?.TagName,
                x.ChangeType,
                x.Criticality,
                x.Modules.Select(m => m.ModuleName).ToList(),
                x.Summary))
            .ToList();

        var usedDecisions = decisions
            .Where(x => decisionIds.Contains(x.Id))
            .Select(x => new DecisionResponse(
                x.Id,
                x.DecidedAt,
                x.Title,
                x.Description,
                x.Module,
                x.CommitId,
                x.Commit?.CommitSha,
                x.Commit?.Release?.TagName))
            .ToList();

        return new HistoryAnswerResponse(
            result.Summary, filter, result.Items, result.Others, commits, usedDecisions);
    }

    private async Task<HistoryFilter> InterpretAsync(
        IAIProvider ai, int repositoryId, string question, DateOnly today, CancellationToken cancellationToken)
    {
        var context = await _contextService.GetAsync(repositoryId, cancellationToken);
        var releases = await _releaseQueryService.ListRecentAsync(repositoryId, MaxReleases, cancellationToken);

        var input = new HistoryInterpretInput
        {
            Question = question,
            Today = today,
            Modules = context.Modules
                .Select(x => new HistoryInputModule { Name = x.Name, Description = x.Description })
                .ToList(),
            Releases = releases
                .Select(x => new HistoryInputRelease
                {
                    TagName = x.TagName,
                    IsDraft = x.Status == ReleaseStatus.Draft,
                    PublishedAt = x.PublishedAt == null ? null : DateOnly.FromDateTime(x.PublishedAt.Value.ToLocalTime())
                })
                .ToList()
        };

        var filter = await ai.InterpretHistoryQuestionAsync(input, cancellationToken);

        // modulo ou versao que nao existe zeraria a busca: melhor ficar sem o filtro
        var moduleExists = input.Modules.Any(x => x.Name == filter.Module);
        var releaseExists = input.Releases.Any(x => x.TagName == filter.ReleaseTag);

        return new HistoryFilter
        {
            Module = moduleExists ? filter.Module : null,
            From = filter.From,
            To = filter.To,
            ReleaseTag = releaseExists ? filter.ReleaseTag : null,
            ChangeType = filter.ChangeType,
            MinCriticality = filter.MinCriticality,
            Subject = filter.Subject
        };
    }

    // sem a chave da OpenAI a busca ainda funciona, so pelos filtros e por data
    private async Task<Vector?> EmbedSubjectAsync(string? subject, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(subject) || !_embeddingProvider.IsConfigured)
        {
            return null;
        }

        var vectors = await _embeddingProvider.GenerateAsync([subject], cancellationToken);

        return new Vector(vectors[0]);
    }

    private static HistoryAnswerInput BuildAnswerInput(
        string question, DateOnly today, List<CommitAnalysis> analyses, List<Decision> decisions)
    {
        return new HistoryAnswerInput
        {
            Question = question,
            Today = today,
            Commits = analyses
                .Select(x => new HistoryAnswerInputCommit
                {
                    Id = x.CommitId,
                    CommitSha = x.Commit!.CommitSha,
                    CommitTimestamp = x.Commit.CommitTimestamp,
                    ReleaseTag = x.Commit.Release?.TagName,
                    ChangeType = x.ChangeType,
                    Criticality = x.Criticality,
                    Modules = x.Modules.Select(m => m.ModuleName).ToList(),
                    Summary = x.Summary,
                    UserChanges = x.UserChanges,
                    Location = x.Location
                })
                .ToList(),
            Decisions = decisions
                .Select(x => new HistoryAnswerInputDecision
                {
                    Id = x.Id,
                    DecidedAt = x.DecidedAt,
                    Module = x.Module,
                    ReleaseTag = x.Commit?.Release?.TagName,
                    Title = x.Title,
                    Description = x.Description
                })
                .ToList()
        };
    }
}
