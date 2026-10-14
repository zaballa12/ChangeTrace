using AgenteDocumentacao.Domain.Enums;

namespace AgenteDocumentacao.Integrations.AI;

/// <summary>
/// Analise de um commit. E o schema que os providers devem produzir e o que o
/// CommitAnalyzer transforma em CommitAnalysis.
/// </summary>
public sealed class AIResult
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
    public IReadOnlyList<string> Modules { get; init; } = [];
}
