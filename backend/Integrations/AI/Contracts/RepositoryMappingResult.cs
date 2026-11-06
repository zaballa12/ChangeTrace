namespace ChangeTrace.Api.Integrations.AI.Contracts;

public sealed class RepositoryMappingResult
{
    public required string Summary { get; init; }

    public IReadOnlyList<RepositoryMappingResultModule> Modules { get; init; } =
        new List<RepositoryMappingResultModule>();
}

public sealed class RepositoryMappingResultModule
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = new List<string>();
}
