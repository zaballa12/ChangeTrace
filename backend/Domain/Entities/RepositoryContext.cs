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

    /// <summary>O que o sistema faz, stack e organizacao do codigo.</summary>
    public string? Summary { get; set; }

    /// <summary>Regras especificas do projeto, escritas pelo usuario.</summary>
    public string? AdditionalInstructions { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>Situacao do mapeamento. Pending coloca o repositorio na fila do RepositoryMappingWorker.</summary>
    public MappingStatus MappingStatus { get; set; } = MappingStatus.Pending;

    /// <summary>Motivo da falha quando MappingStatus e Failed.</summary>
    public string? MappingError { get; set; }

    /// <summary>Lista oficial: a analise de commit so usa nomes daqui.</summary>
    public ICollection<RepositoryModule> Modules { get; set; } = new List<RepositoryModule>();
}
