namespace ChangeTrace.Api.Domain.Enums;

/// <summary>
/// Situacao da release. Acrescentar valor no fim e seguro; reordenar corrompe o que ja esta gravado.
/// </summary>
public enum ReleaseStatus
{
    /// <summary>Branch ou tag criada; a versao ainda nao foi pra producao.</summary>
    InPreparation = 0,

    /// <summary>Marcada como publicada na tela, com a data em PublishedAt.</summary>
    Published = 1
}
