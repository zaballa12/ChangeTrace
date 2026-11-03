using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Integrations.AI.Contracts;

/// <summary>
/// O que volta da IA na analise de um commit. E o schema que os providers devem produzir
/// e o que o CommitAnalyzer transforma na entidade CommitAnalysis.
/// </summary>
public sealed class CommitAnalysisResult
{
    public required string Summary { get; init; }

    public ChangeType ChangeType { get; init; }
    public Criticality Criticality { get; init; }

    /// <summary>O que muda pra quem usa o sistema, em topicos curtos.</summary>
    public IReadOnlyList<string> UserChanges { get; init; } = new List<string>();

    /// <summary>O que testar ou o que pode quebrar, em topicos curtos.</summary>
    public IReadOnlyList<string> AttentionPoints { get; init; } = new List<string>();

    public bool ChangesDatabase { get; init; }
    public bool ChangesApi { get; init; }
    public bool AddsDependency { get; init; }
    public bool ChangesConfig { get; init; }
    public bool HasTests { get; init; }

    /// <summary>Esforco pra revisar o commit, de 1 (trivial) a 5 (muito alto).</summary>
    public int ReviewEffort { get; init; }

    public bool IsBreakingChange { get; init; }

    /// <summary>Confianca da analise, de 0 a 1.</summary>
    public decimal Confidence { get; init; }

    /// <summary>Modulos do sistema que o commit alterou.</summary>
    public IReadOnlyList<string> Modules { get; init; } = new List<string>();
}
