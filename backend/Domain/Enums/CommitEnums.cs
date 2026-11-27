namespace ChangeTrace.Api.Domain.Enums;

// enums do modulo de commits. Acrescentar valor no fim e seguro; reordenar corrompe o que ja esta gravado

public enum CommitStatus
{
    Pending = 0,
    Processing = 1,
    Analyzed = 2,
    Skipped = 3,
    Failed = 4,

    NotAnalyzed = 5
}

public enum ChangeType
{
    Feature = 0,

    Improvement = 1,

    Fix = 2,

    Refactor = 3,

    Performance = 4,

    Security = 5,

    Chore = 6
}

public enum Criticality
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}
