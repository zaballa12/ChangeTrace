using AgenteDocumentacao.Domain.Enums;

namespace AgenteDocumentacao.Domain.Entities;

/// <summary>
/// Resultado do enriquecimento do commit pela IA. Um por commit.
/// </summary>
public class CommitAnalysis
{
    public int Id { get; set; }

    public int CommitId { get; set; }
    public Commit? Commit { get; set; }

    public string Summary { get; set; } = string.Empty;

    public ChangeType ChangeType { get; set; }
    public Criticality Criticality { get; set; }

    public string? FunctionalImpact { get; set; }
    public string? TechnicalImpact { get; set; }

    public bool IsBreakingChange { get; set; }

    /// <summary>Confianca da analise, de 0 a 1.</summary>
    public decimal Confidence { get; set; }

    /// <summary>Quem analisou: gemini-api, claude-code-cli, etc.</summary>
    public string Provider { get; set; } = string.Empty;
    public string? Model { get; set; }

    public DateTime AnalyzedAt { get; set; }

    public ICollection<CommitModule> Modules { get; set; } = new List<CommitModule>();
}
