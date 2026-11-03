namespace ChangeTrace.Api.Domain.Enums;

/// <summary>
/// Situacao da release. Acrescentar valor no fim e seguro; reordenar corrompe o que ja esta gravado.
/// </summary>
public enum ReleaseStatus
{
    /// <summary>Rascunho: existe so no ChangeTrace; vai pro GitHub quando for publicado.</summary>
    Draft = 0,

    /// <summary>Publicada: existe no GitHub, com a tag criada.</summary>
    Published = 1
}
