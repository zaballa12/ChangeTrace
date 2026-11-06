namespace ChangeTrace.Api.Domain.Enums;

public enum CommitStatus
{
    Pending = 0,
    Processing = 1,
    Analyzed = 2,
    Skipped = 3,
    Failed = 4,

    NotAnalyzed = 5
}
