using System.ComponentModel.DataAnnotations;
using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

public sealed class ListReleasesRequest
{
    public int? RepositoryId { get; init; }

    /// <summary>Publicadas a partir desta data. Rascunhos (sem data de publicacao) ficam de fora.</summary>
    public DateTime? From { get; init; }

    public DateTime? To { get; init; }

    public ReleaseStatus? Status { get; init; }

    public string? Search { get; init; }

    public string? SortBy { get; init; }
    public bool SortDesc { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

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
    int PendingCommits,
    int UnanalyzedCommits,
    ReleaseContentStatus? ContentStatus,
    int? ParentReleaseId,
    string? ParentTagName);

public sealed record ReleaseDetailResponse(
    int Id,
    string RepositoryFullName,
    string TagName,
    string? Target,
    string? Title,
    string? Notes,
    ReleaseStatus Status,
    bool IsPrerelease,
    string? AuthorLogin,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    string? GitHubUrl,
    int? ParentReleaseId,
    IReadOnlyList<ReleaseHotfixResponse> Hotfixes,
    ReleaseSummaryResponse Summary,
    IReadOnlyList<ReleaseCommitResponse> Commits);

public sealed record ReleaseHotfixResponse(
    int Id,
    string TagName,
    ReleaseStatus Status,
    DateTime? PublishedAt,
    int Commits,
    int Fixes);

public sealed record ReleaseSummaryResponse(
    int Commits,
    int AnalyzedCommits,
    int PendingCommits,
    int FailedCommits,
    int NotAnalyzedCommits,
    DateTime? FirstCommitAt,
    double? CycleTimeDays,
    IReadOnlyList<CountByChangeTypeResponse> ByChangeType,
    IReadOnlyList<CountByCriticalityResponse> ByCriticality,
    IReadOnlyList<CountByModuleResponse> TopModules,
    IReadOnlyList<CountByAuthorResponse> TopAuthors);

public sealed record ReleaseCommitResponse(
    int Id,
    string CommitSha,
    string Message,
    string? AuthorName,
    DateTime CommitTimestamp,
    CommitStatus Status,
    ChangeType? ChangeType,
    Criticality? Criticality,
    string? Summary);

public sealed record UnreleasedSummaryResponse(
    int Commits,
    int Features,
    int Improvements,
    int Fixes,
    int PendingCommits,
    int NotAnalyzedCommits,
    DateTime? LatestCommitAt);

public sealed record CreateReleaseRequest(
    int RepositoryId,
    [Required, MaxLength(200)] string TagName,
    [MaxLength(400)] string? Target,
    [MaxLength(500)] string? Title,
    string? Notes,
    bool IsPrerelease,
    int? ParentReleaseId);

/// <summary>
/// Alteracao da release. Rascunho: tudo muda. Publicada: so titulo, notas e pre-release
/// (vao pro GitHub); tag e target sao ignorados, porque a tag publicada ja aponta pra um commit fixo.
/// </summary>
public sealed record UpdateReleaseRequest(
    [Required, MaxLength(200)] string TagName,
    [MaxLength(400)] string? Target,
    [MaxLength(500)] string? Title,
    string? Notes,
    bool IsPrerelease,
    int? ParentReleaseId);

public sealed record ReleasePreviewRequest(int RepositoryId, string TagName, string? Target);

public sealed record ReleasePreviewResponse(
    /// <summary>A tag ja existe no GitHub: a release usa o commit dela, e o target e ignorado.</summary>
    bool TagExists,
    string HeadRef,
    IReadOnlyList<ReleasePreviewCommitResponse> Commits);

public sealed record ReleasePreviewCommitResponse(
    string CommitSha,
    string Message,
    string? AuthorName,
    DateTime CommitTimestamp,
    ChangeType? ChangeType,
    /// <summary>Tag da release em que o commit ja esta: ele nao muda de release.</summary>
    string? AlreadyInReleaseTag);
