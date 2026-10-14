namespace AgenteDocumentacao.Domain.Entities;

/// <summary>
/// Modulo do sistema afetado pelo commit, identificado na analise.
/// Tabela propria pra permitir agrupar no dashboard.
/// </summary>
public class CommitModule
{
    public int Id { get; set; }

    public int CommitAnalysisId { get; set; }
    public CommitAnalysis? CommitAnalysis { get; set; }

    public string ModuleName { get; set; } = string.Empty;
}
