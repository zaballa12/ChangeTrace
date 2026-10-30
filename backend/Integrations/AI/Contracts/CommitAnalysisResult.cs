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

    public string? FunctionalImpact { get; init; }
    public string? TechnicalImpact { get; init; }

    public bool IsBreakingChange { get; init; }

    /// <summary>Confianca da analise, de 0 a 1.</summary>
    public decimal Confidence { get; init; }

    /// <summary>Modulos do sistema que o commit alterou.</summary>
    public IReadOnlyList<string> Modules { get; init; } = new List<string>();
}
