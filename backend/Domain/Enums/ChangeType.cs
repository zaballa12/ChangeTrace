namespace AgenteDocumentacao.Domain.Enums;

public enum ChangeType
{
    /// <summary>Funcionalidade que nao existia.</summary>
    Feature = 0,

    /// <summary>Melhoria em algo que ja existia, muda o comportamento visivel.</summary>
    Improvement = 1,

    /// <summary>Correcao de defeito.</summary>
    Fix = 2,

    /// <summary>Reorganizacao de codigo sem mudar comportamento.</summary>
    Refactor = 3,

    /// <summary>Mesma funcionalidade, mais rapida ou mais leve.</summary>
    Performance = 4,

    /// <summary>Correcao ou reforco de seguranca.</summary>
    Security = 5,

    /// <summary>Build, dependencias, CI, formatacao, teste, documentacao.</summary>
    Chore = 6
}
