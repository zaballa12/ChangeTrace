using System.ComponentModel.DataAnnotations;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

public sealed record RepositoryContextResponse(
    string? Summary,
    string? AdditionalInstructions,
    IReadOnlyList<RepositoryModuleDto> Modules,
    DateTime UpdatedAt,
    MappingStatus MappingStatus,
    /// <summary>Motivo da falha quando MappingStatus e Failed.</summary>
    string? MappingError)
{
    /// <summary>Monta a resposta a partir da entidade. Modulos em ordem alfabetica.</summary>
    public static RepositoryContextResponse From(RepositoryContext context)
    {
        var modules = new List<RepositoryModuleDto>();

        foreach (var module in context.Modules.OrderBy(x => x.Name))
        {
            modules.Add(RepositoryModuleDto.From(module));
        }

        return new RepositoryContextResponse(
            context.Summary,
            context.AdditionalInstructions,
            modules,
            context.UpdatedAt,
            context.MappingStatus,
            context.MappingError);
    }
}

public sealed record RepositoryModuleDto(
    [Required, MaxLength(200)] string Name,
    [MaxLength(1000)] string? Description,
    IReadOnlyList<string>? Paths)
{
    public static RepositoryModuleDto From(RepositoryModule module)
    {
        return new RepositoryModuleDto(module.Name, module.Description, module.Paths);
    }
}

/// <summary>
/// Substitui o contexto inteiro: o que nao vier na lista de modulos e removido.
/// </summary>
public sealed record UpdateRepositoryContextRequest(
    string? Summary,
    string? AdditionalInstructions,
    [Required] IReadOnlyList<RepositoryModuleDto> Modules);
