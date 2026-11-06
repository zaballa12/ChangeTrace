namespace ChangeTrace.Api.Domain.Enums;

/// <summary>
/// Situacao do mapeamento do repositorio. Funciona como a fila: o RepositoryMappingWorker
/// pega os Pending. Acrescentar valor no fim e seguro; reordenar corrompe o que ja esta gravado.
/// </summary>
public enum MappingStatus
{
    Pending = 0,

    Running = 1,

    Done = 2,

    Failed = 3
}
