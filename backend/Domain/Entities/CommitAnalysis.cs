using ChangeTrace.Api.Domain.Enums;
using Pgvector;

namespace ChangeTrace.Api.Domain.Entities;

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

    public List<string> UserChanges { get; set; } = new List<string>();

    public List<string> AttentionPoints { get; set; } = new List<string>();

    // caminho no menu ate onde a mudanca aparece; so quando ha um lugar pra ver
    public string? Location { get; set; }

    // indicadores; nulos nas analises antigas, que nao tinham
    public bool? ChangesDatabase { get; set; }
    public bool? ChangesApi { get; set; }
    public bool? AddsDependency { get; set; }
    public bool? ChangesConfig { get; set; }
    public bool? HasTests { get; set; }

    /// <summary>Esforco pra revisar o commit, de 1 (trivial) a 5 (muito alto).</summary>
    public int? ReviewEffort { get; set; }

    /// <summary>Confianca da analise, de 0 a 1.</summary>
    public decimal Confidence { get; set; }

    public AiProvider Provider { get; set; }
    public string? Model { get; set; }

    public DateTime AnalyzedAt { get; set; }

    // vetor do texto da analise, pra busca por assunto. Nulo enquanto nao foi gerado
    public Vector? Embedding { get; set; }

    public ICollection<CommitModule> Modules { get; set; } = new List<CommitModule>();
}
