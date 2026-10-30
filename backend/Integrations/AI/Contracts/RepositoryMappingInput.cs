namespace ChangeTrace.Api.Integrations.AI.Contracts;

/// <summary>
/// O que vai pra IA no mapeamento do repositorio, que gera o contexto.
/// Montado pelo RepositoryMapper.
/// </summary>
public sealed class RepositoryMappingInput
{
    public int RepositoryId { get; init; }
    public required string RepositoryFullName { get; init; }

    /// <summary>Copia do codigo na branch monitorada. Usado pelos providers CLI.</summary>
    public string? CodePath { get; init; }
}
