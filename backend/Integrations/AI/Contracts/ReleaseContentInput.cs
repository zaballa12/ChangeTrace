using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Integrations.AI.Contracts;

public sealed class ReleaseContentInput
{
    public required string RepositoryFullName { get; init; }
    public required string TagName { get; init; }

    public string? SystemSummary { get; init; }
    public IReadOnlyList<ReleaseContentInputModule> Modules { get; init; } = new List<ReleaseContentInputModule>();
    public string? AdditionalInstructions { get; init; }

    public IReadOnlyList<ReleaseContentInputCommit> Commits { get; init; } = new List<ReleaseContentInputCommit>();
}

public sealed class ReleaseContentInputModule
{
    public required string Name { get; init; }
    public string? Description { get; init; }
}

public sealed class ReleaseContentInputCommit
{
    public int Id { get; init; }
    public required string Message { get; init; }

    public string? AuthorName { get; init; }
    public DateTime CommitTimestamp { get; init; }

    public ChangeType ChangeType { get; init; }
    public Criticality Criticality { get; init; }

    public required string Summary { get; init; }
    public IReadOnlyList<string> UserChanges { get; init; } = new List<string>();
    public IReadOnlyList<string> AttentionPoints { get; init; } = new List<string>();
    public string? Location { get; init; }
    public IReadOnlyList<string> Modules { get; init; } = new List<string>();
}
