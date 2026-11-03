using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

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

    /// <summary>Texto corrido das analises antigas. As novas usam UserChanges e AttentionPoints.</summary>
    public string? FunctionalImpact { get; set; }
    public string? TechnicalImpact { get; set; }

    /// <summary>O que muda pra quem usa o sistema, em topicos curtos.</summary>
    public List<string> UserChanges { get; set; } = new List<string>();

    /// <summary>O que testar ou o que pode quebrar, em topicos curtos.</summary>
    public List<string> AttentionPoints { get; set; } = new List<string>();

    // indicadores; nulos nas analises antigas, que nao tinham
    public bool? ChangesDatabase { get; set; }
    public bool? ChangesApi { get; set; }
    public bool? AddsDependency { get; set; }
    public bool? ChangesConfig { get; set; }
    public bool? HasTests { get; set; }

    /// <summary>Esforco pra revisar o commit, de 1 (trivial) a 5 (muito alto).</summary>
    public int? ReviewEffort { get; set; }

    public bool IsBreakingChange { get; set; }

    /// <summary>Confianca da analise, de 0 a 1.</summary>
    public decimal Confidence { get; set; }

    /// <summary>Quem analisou.</summary>
    public AiProvider Provider { get; set; }
    public string? Model { get; set; }

    public DateTime AnalyzedAt { get; set; }

    public ICollection<CommitModule> Modules { get; set; } = new List<CommitModule>();
}
