using System.ComponentModel.DataAnnotations;

namespace AgenteDocumentacao.Api.Dtos;

public sealed record RepositoryContextResponse(
    string? Summary,
    string? AdditionalInstructions,
    IReadOnlyList<RepositoryModuleDto> Modules,
    DateTime UpdatedAt);

public sealed record RepositoryModuleDto(
    [Required, MaxLength(200)] string Name,
    [MaxLength(1000)] string? Description,
    IReadOnlyList<string>? Paths);

/// <summary>
/// Substitui o contexto inteiro: o que nao vier na lista de modulos e removido.
/// </summary>
public sealed record UpdateRepositoryContextRequest(
    string? Summary,
    string? AdditionalInstructions,
    [Required] IReadOnlyList<RepositoryModuleDto> Modules);
