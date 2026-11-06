using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

public sealed class DashboardFilterRequest
{
    public int? RepositoryId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}

public sealed record DashboardSummaryResponse(
    int TotalCommits,
    int AnalyzedCommits,
    int PendingCommits,
    int FailedCommits,
    int BreakingChanges,
    int Additions,
    int Deletions,
    int ChangedFiles);

public sealed record CountByCriticalityResponse(Criticality Criticality, int Count);

public sealed record CountByChangeTypeResponse(ChangeType ChangeType, int Count);

public sealed record CountByAuthorResponse(string Author, int Count);

public sealed record CountByModuleResponse(string Module, int Count);

public sealed record CountByDayResponse(DateOnly Day, int Count);
