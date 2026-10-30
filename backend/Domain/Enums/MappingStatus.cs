namespace ChangeTrace.Api.Domain.Enums;

/// <summary>
/// Situacao do mapeamento do repositorio. Funciona como a fila: o RepositoryMappingWorker
/// pega os Pending. Acrescentar valor no fim e seguro; reordenar corrompe o que ja esta gravado.
/// </summary>
public enum MappingStatus
{
    /// <summary>Na fila, esperando o worker.</summary>
    Pending = 0,

    /// <summary>A IA esta explorando o codigo.</summary>
    Running = 1,

    /// <summary>Mapeado; resumo e modulos gravados.</summary>
    Done = 2,

    /// <summary>Deu erro; o motivo fica em MappingError.</summary>
    Failed = 3
}
