namespace ChangeTrace.Api.Domain.Enums;

// enums do modulo de releases. Acrescentar valor no fim e seguro; reordenar corrompe o que ja esta gravado

public enum ReleaseStatus
{
    Draft = 0,

    Published = 1
}

public enum ReleaseContentStatus
{
    Pending = 0,

    Processing = 1,

    Done = 2,

    Failed = 3
}

public enum ReleaseContentSection
{
    Feature = 0,

    Improvement = 1,

    Fix = 2,

    Internal = 3
}

public enum ReleaseContentAudience
{
    Customer = 0,

    Internal = 1
}
