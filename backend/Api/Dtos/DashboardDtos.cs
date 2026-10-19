using AgenteDocumentacao.Domain.Enums;

namespace AgenteDocumentacao.Api.Dtos;

/// <summary>Numeros gerais do periodo.</summary>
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

/// <summary>Contagem de commits por dia.</summary>
public sealed record CountByDayResponse(DateOnly Day, int Count);
