using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Integrations.AI.Contracts;

public sealed class CommitAnalysisResult
{
    public required string Summary { get; init; }

    public ChangeType ChangeType { get; init; }
    public Criticality Criticality { get; init; }

    public IReadOnlyList<string> UserChanges { get; init; } = new List<string>();

    public IReadOnlyList<string> AttentionPoints { get; init; } = new List<string>();

    public string? Location { get; init; }

    public string? Decision { get; init; }

    public bool ChangesDatabase { get; init; }
    public bool ChangesApi { get; init; }
    public bool AddsDependency { get; init; }
    public bool ChangesConfig { get; init; }
    public bool HasTests { get; init; }

    /// <summary>Esforco pra revisar o commit, de 1 (trivial) a 5 (muito alto).</summary>
    public int ReviewEffort { get; init; }

    /// <summary>Confianca da analise, de 0 a 1.</summary>
    public decimal Confidence { get; init; }

    public IReadOnlyList<string> Modules { get; init; } = new List<string>();
}
