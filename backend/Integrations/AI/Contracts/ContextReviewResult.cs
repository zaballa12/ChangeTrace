namespace ChangeTrace.Api.Integrations.AI.Contracts;

public sealed class ContextReviewResult
{
    public IReadOnlyList<ContextReviewResultChange> Changes { get; init; } = new List<ContextReviewResultChange>();
}

// um formato so pros tres tipos: cada tipo usa os campos dele e ignora o resto
public sealed class ContextReviewResultChange
{
    // texto, nao enum: tipo que a IA inventar descarta so aquele ajuste, nao a revisao inteira
    public string? Type { get; init; }

    // NewModule e UpdateModule
    public string? Module { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string>? Paths { get; init; }

    // UpdateSummarySection
    public string? Section { get; init; }
    public string? Content { get; init; }
    public IReadOnlyList<string>? Evidence { get; init; }

    public string? Reason { get; init; }
}
