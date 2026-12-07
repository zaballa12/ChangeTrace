using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI;

public interface IAIProvider
{
    AiProvider Provider { get; }

    Task<CommitAnalysisResult> AnalyzeCommitAsync(CommitAnalysisInput input, CancellationToken cancellationToken);

    Task<RepositoryMappingResult> MapRepositoryAsync(RepositoryMappingInput input, CancellationToken cancellationToken);

    Task<ContextReviewResult> ReviewContextAsync(ContextReviewInput input, CancellationToken cancellationToken);

    Task<ReleaseContentResult> GenerateReleaseContentAsync(ReleaseContentInput input, CancellationToken cancellationToken);

    Task<HistoryFilter> InterpretHistoryQuestionAsync(HistoryInterpretInput input, CancellationToken cancellationToken);

    Task<HistoryAnswerResult> AnswerHistoryQuestionAsync(HistoryAnswerInput input, CancellationToken cancellationToken);
}
