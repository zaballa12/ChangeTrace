using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Integrations.AI.Contracts;

public sealed class ReleaseContentResult
{
    public IReadOnlyList<ReleaseContentResultItem> Items { get; init; } = new List<ReleaseContentResultItem>();
}

public sealed class ReleaseContentResultItem
{
    public ReleaseContentSection Section { get; init; }
    public ReleaseContentAudience Audience { get; init; }

    public string? Module { get; init; }

    public required string Title { get; init; }
    public string? CustomerText { get; init; }
    public required string TechnicalText { get; init; }

    public bool IsHighlight { get; init; }

    public IReadOnlyList<int> CommitIds { get; init; } = new List<int>();
}
