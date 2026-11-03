using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

/// <summary>Filtros da lista de releases. Vem da query string; todos opcionais.</summary>
public sealed class ListReleasesRequest
{
    public int? RepositoryId { get; init; }

    /// <summary>Publicadas a partir desta data. Rascunhos (sem data de publicacao) ficam de fora.</summary>
    public DateTime? From { get; init; }

    /// <summary>Publicadas ate esta data.</summary>
    public DateTime? To { get; init; }

    public ReleaseStatus? Status { get; init; }

    /// <summary>Parte da tag ou do titulo.</summary>
    public string? Search { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

/// <summary>Release na lista: o suficiente pra montar a linha da tabela.</summary>
public sealed record ReleaseListItemResponse(
    int Id,
    string TagName,
    string? Title,
    ReleaseStatus Status,
    bool IsPrerelease,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    int Commits,
    int Features,
    int Improvements,
    int Fixes,
    int BreakingChanges,
    /// <summary>Commits ainda na fila (Pending ou Processing).</summary>
    int PendingCommits);

/// <summary>Release completa, com o mini dashboard e os commits pro changelog.</summary>
public sealed record ReleaseDetailResponse(
    int Id,
    string RepositoryFullName,
    string TagName,
    string? Title,
    string? Notes,
    ReleaseStatus Status,
    bool IsPrerelease,
    string? AuthorLogin,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    /// <summary>Pagina da release no GitHub. Nulo no rascunho, que so existe aqui.</summary>
    string? GitHubUrl,
    /// <summary>Tag da release anterior cadastrada: de onde comeca o intervalo.</summary>
    string? PreviousTagName,
    ReleaseSummaryResponse Summary,
    IReadOnlyList<ReleaseCommitResponse> Commits);

/// <summary>Numeros do mini dashboard da release.</summary>
public sealed record ReleaseSummaryResponse(
    int Commits,
    int AnalyzedCommits,
    int PendingCommits,
    int FailedCommits,
    int BreakingChanges,
    int Additions,
    int Deletions,
    int ChangedFiles,
    /// <summary>Data do commit mais antigo da release: comeco do tempo de ciclo.</summary>
    DateTime? FirstCommitAt,
    /// <summary>Do commit mais antigo ate a publicacao (rascunho: ate agora). Nulo sem commits.</summary>
    double? CycleTimeDays,
    IReadOnlyList<CountByChangeTypeResponse> ByChangeType,
    IReadOnlyList<CountByCriticalityResponse> ByCriticality,
    IReadOnlyList<CountByModuleResponse> TopModules,
    IReadOnlyList<CountByAuthorResponse> TopAuthors);

/// <summary>Commit da release, enxuto: a tela agrupa por tipo pra montar o changelog.</summary>
public sealed record ReleaseCommitResponse(
    int Id,
    string CommitSha,
    string Message,
    string? AuthorName,
    DateTime CommitTimestamp,
    CommitStatus Status,
    ChangeType? ChangeType,
    Criticality? Criticality,
    bool? IsBreakingChange,
    string? Summary);

/// <summary>O que ainda nao saiu em nenhuma versao: o cartao "Em desenvolvimento".</summary>
public sealed record UnreleasedSummaryResponse(
    int Commits,
    int Features,
    int Improvements,
    int Fixes,
    int BreakingChanges,
    int PendingCommits,
    DateTime? LatestCommitAt);
