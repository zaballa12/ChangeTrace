using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

/// <summary>
/// O que a IA sabe do repositorio antes de analisar um commit: resumo do sistema,
/// modulos oficiais e instrucoes do usuario. Relacao 1:1 com Repository.
/// O mapeamento preenche ao cadastrar o repositorio; depois o usuario edita pela tela.
/// Toda gravacao passa pelo RepositoryContextService, que guarda as regras.
/// </summary>
public class RepositoryContext
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

    public string? Summary { get; set; }

    public string? AdditionalInstructions { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>Situacao do mapeamento. Pending coloca o repositorio na fila do RepositoryMappingWorker.</summary>
    public MappingStatus MappingStatus { get; set; } = MappingStatus.Pending;

    public string? MappingError { get; set; }

    // revisao: ajusta o contexto sem refazer do zero. Nulo enquanto nunca foi pedida;
    // Pending coloca na fila do RepositoryMappingWorker
    public MappingStatus? ReviewStatus { get; set; }

    public string? ReviewError { get; set; }

    // ultima revisao ou mapeamento: a proxima revisao olha os commits analisados depois disso
    public DateTime? ReviewedAt { get; set; }

    /// <summary>Lista oficial: a analise de commit so usa nomes daqui.</summary>
    public ICollection<RepositoryModule> Modules { get; set; } = new List<RepositoryModule>();
}
