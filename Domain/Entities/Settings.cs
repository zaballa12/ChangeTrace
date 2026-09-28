namespace AgenteDocumentacao.Domain.Entities;

/// <summary>
/// Configuracao do sistema. Tabela de linha unica (Id = 1).
/// Nao inclui a connection string, que precisa existir antes do banco.
/// </summary>
public class Settings
{
    public int Id { get; set; }

    // GitHub
    public string GitHubOwner { get; set; } = string.Empty;
    public string GitHubRepo { get; set; } = string.Empty;
    public string GitHubBranch { get; set; } = "main";
    public string? GitHubToken { get; set; }
    public string? GitHubWebhookSecret { get; set; }

    // Analise
    public string? AnalysisProvider { get; set; }
    public string? AnalysisModel { get; set; }

    /// <summary>Intervalo do BackgroundService quando a fila esta vazia.</summary>
    public int QueuePollingSeconds { get; set; } = 10;

    public DateTime UpdatedAt { get; set; }
}
