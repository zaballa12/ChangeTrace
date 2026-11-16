using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

public sealed class ListCommitsRequest
{
    public int? RepositoryId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }

    public string? Author { get; init; }

    public Criticality? Criticality { get; init; }
    public ChangeType? ChangeType { get; init; }

    public string? Module { get; init; }

    public int? ReleaseId { get; init; }

    public bool Unreleased { get; init; }

    public CommitStatus? Status { get; init; }

    public string? SortBy { get; init; }
    public bool SortDesc { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed record CommitListItemResponse(
    int Id,
    string CommitSha,
    string Message,
    string? AuthorName,
    DateTime CommitTimestamp,
    int Additions,
    int Deletions,
    int ChangedFilesCount,
    CommitStatus Status,
    string RepositoryFullName,
    ChangeType? ChangeType,
    Criticality? Criticality,
    string? Summary,
    int? ReleaseId,
    string? ReleaseTag);

public sealed record CommitDetailResponse(
    int Id,
    string CommitSha,
    string Message,
    string? AuthorName,
    string? AuthorEmail,
    DateTime CommitTimestamp,
    string? CommitUrl,
    int Additions,
    int Deletions,
    int ChangedFilesCount,
    CommitStatus Status,
    DateTime CreatedAt,
    DateTime? StartedAt,
    DateTime? ProcessedAt,
    string? ErrorMessage,
    string RepositoryFullName,
    int? ReleaseId,
    string? ReleaseTag,
    IReadOnlyList<CommitFileResponse> Files,
    CommitAnalysisResponse? Analysis,
    IReadOnlyList<CommitAnnotationResponse> Annotations);

public sealed record CommitFileResponse(
    string FileName,
    string Status,
    int Additions,
    int Deletions,
    int Changes,
    string? PreviousFileName);

public sealed record CommitAnalysisResponse(
    string Summary,
    ChangeType ChangeType,
    Criticality Criticality,
    string? FunctionalImpact,
    string? TechnicalImpact,
    IReadOnlyList<string> UserChanges,
    IReadOnlyList<string> AttentionPoints,
    string? Location,
    bool? ChangesDatabase,
    bool? ChangesApi,
    bool? AddsDependency,
    bool? ChangesConfig,
    bool? HasTests,
    int? ReviewEffort,
    decimal Confidence,
    AiProvider Provider,
    string? Model,
    DateTime AnalyzedAt,
    IReadOnlyList<string> Modules);

public sealed record CommitAnnotationResponse(
    int Id,
    string Content,
    string? Author,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static CommitAnnotationResponse From(CommitAnnotation annotation)
    {
        return new CommitAnnotationResponse(
            annotation.Id,
            annotation.Content,
            annotation.Author,
            annotation.CreatedAt,
            annotation.UpdatedAt);
    }
}

public sealed record QueueAnalysisResponse(int Queued);
