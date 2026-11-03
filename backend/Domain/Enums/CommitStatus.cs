namespace ChangeTrace.Api.Domain.Enums;

public enum CommitStatus
{
    Pending = 0,
    Processing = 1,
    Analyzed = 2,
    Skipped = 3,
    Failed = 4,

    /// <summary>Veio da importacao do historico e nao foi pra fila: analisa quando alguem pedir.</summary>
    NotAnalyzed = 5
}
