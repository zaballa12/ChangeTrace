namespace ChangeTrace.Api.Integrations.AI.Contracts;

public sealed class RepositoryMappingInput
{
    public int RepositoryId { get; init; }
    public required string RepositoryFullName { get; init; }

    public string? CodePath { get; init; }
}
