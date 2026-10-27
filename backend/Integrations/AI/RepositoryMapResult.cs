namespace AgenteDocumentacao.Integrations.AI;

/// <summary>
/// Resultado do mapeamento inicial. E o schema que o repository-mapper produz
/// e o que o RepositoryMapper grava em RepositoryContext.
/// </summary>
public sealed class RepositoryMapResult
{
    public required string Summary { get; init; }

    public IReadOnlyList<RepositoryMapModule> Modules { get; init; } = [];
}

public sealed class RepositoryMapModule
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = [];
}
