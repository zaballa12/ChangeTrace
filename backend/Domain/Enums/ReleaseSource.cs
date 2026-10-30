namespace ChangeTrace.Api.Domain.Enums;

/// <summary>
/// Como uma versao e marcada. Na configuracao do repositorio diz como as releases sao detectadas;
/// na release diz como ela foi criada.
/// Acrescentar valor no fim e seguro; reordenar corrompe o que ja esta gravado.
/// </summary>
public enum ReleaseSource
{
    /// <summary>Nada e detectado sozinho: a release e criada na tela.</summary>
    Manual = 0,

    /// <summary>Criacao de uma branch cujo nome bate com o padrao (ex: 2.26.9.1).</summary>
    Branch = 1,

    /// <summary>Criacao de uma tag cujo nome bate com o padrao (ex: v2.4.0).</summary>
    Tag = 2
}
