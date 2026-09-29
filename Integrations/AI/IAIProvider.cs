namespace AgenteDocumentacao.Integrations.AI;

/// <summary>
/// Motor de analise de commit. Implementado por providers de CLI (Cli/) e de API (Api/).
/// </summary>
public interface IAIProvider
{
    /// <summary>Nome usado em RepositorySettings.AnalysisProvider pra escolher este provider.</summary>
    string Name { get; }

    Task<AIResult> AnalyzeAsync(AIContext context, CancellationToken cancellationToken);
}
