using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI;

/// <summary>
/// Tudo que o ChangeTrace pede pra uma IA. Implementado por providers de CLI (Cli/) e de API (Api/).
/// Cada operacao recebe um {Operacao}Input e devolve um {Operacao}Result (ver Contracts/).
/// </summary>
public interface IAIProvider
{
    /// <summary>Valor gravado em RepositorySettings.AiProvider que escolhe este provider.</summary>
    AiProvider Provider { get; }

    /// <summary>Analisa um commit: resumo, tipo, criticidade, impactos e modulos.</summary>
    Task<CommitAnalysisResult> AnalyzeCommitAsync(CommitAnalysisInput input, CancellationToken cancellationToken);

    /// <summary>Mapeia o repositorio: resumo do sistema e lista de modulos, que viram o contexto da IA.</summary>
    Task<RepositoryMappingResult> MapRepositoryAsync(RepositoryMappingInput input, CancellationToken cancellationToken);
}
