namespace ChangeTrace.Api.Integrations.AI.Contracts;

public sealed class ContextReviewInput
{
    public int RepositoryId { get; init; }
    public required string RepositoryFullName { get; init; }

    public string? CodePath { get; init; }

    // o contexto como esta hoje
    public string? SystemSummary { get; init; }
    public IReadOnlyList<CommitAnalysisInputModule> Modules { get; init; } = new List<CommitAnalysisInputModule>();

    // commits analisados desde a ultima revisao: a pista de onde olhar
    public IReadOnlyList<ContextReviewInputCommit> Commits { get; init; } = new List<ContextReviewInputCommit>();
}

public sealed class ContextReviewInputCommit
{
    public required string CommitSha { get; init; }
    public required string Summary { get; init; }
    public IReadOnlyList<string> Modules { get; init; } = new List<string>();
}
