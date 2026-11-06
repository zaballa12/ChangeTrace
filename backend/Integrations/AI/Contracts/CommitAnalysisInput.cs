namespace ChangeTrace.Api.Integrations.AI.Contracts;

public sealed class CommitAnalysisInput
{
    public int RepositoryId { get; init; }
    public required string RepositoryFullName { get; init; }

    public string? CodePath { get; init; }

    // contexto do repositorio (RepositoryContext): o que a IA ja sabe antes de olhar o commit
    public string? SystemSummary { get; init; }
    public IReadOnlyList<CommitAnalysisInputModule> Modules { get; init; } = new List<CommitAnalysisInputModule>();
    public string? AdditionalInstructions { get; init; }

    public required string CommitSha { get; init; }
    public required string CommitMessage { get; init; }

    public string? AuthorName { get; init; }
    public DateTime CommitTimestamp { get; init; }

    public IReadOnlyList<CommitAnalysisInputFile> Files { get; init; } = new List<CommitAnalysisInputFile>();
}

public sealed class CommitAnalysisInputModule
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = new List<string>();
}

public sealed class CommitAnalysisInputFile
{
    public required string FileName { get; init; }
    public required string Status { get; init; }

    public int Additions { get; init; }
    public int Deletions { get; init; }

    public string? Patch { get; init; }
}
