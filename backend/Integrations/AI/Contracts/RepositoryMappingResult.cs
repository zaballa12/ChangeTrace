namespace ChangeTrace.Api.Integrations.AI.Contracts;

/// <summary>
/// O que volta da IA no mapeamento do repositorio. E o schema que o repository-mapper produz
/// e o que vira o RepositoryContext.
/// </summary>
public sealed class RepositoryMappingResult
{
    public required string Summary { get; init; }

    public IReadOnlyList<RepositoryMappingResultModule> Modules { get; init; } =
        new List<RepositoryMappingResultModule>();
}

/// <summary>Modulo sugerido pela IA.</summary>
public sealed class RepositoryMappingResultModule
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = new List<string>();
}
