using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Integrations.AI;

/// <summary>
/// Motor de analise de commit. Implementado por providers de CLI (Cli/) e de API (Api/).
/// </summary>
public interface IAIProvider
{
    /// <summary>Valor gravado em RepositorySettings.AiProvider que escolhe este provider.</summary>
    AiProvider Provider { get; }

    Task<AIResult> AnalyzeAsync(AIContext context, CancellationToken cancellationToken);
}
