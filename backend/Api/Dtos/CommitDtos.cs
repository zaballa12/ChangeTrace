using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

/// <summary>Filtros da listagem de commits. Vem da query string; todos opcionais.</summary>
public sealed class ListCommitsRequest
{
    public int? RepositoryId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }

    /// <summary>Parte do nome do autor.</summary>
    public string? Author { get; init; }

    public Criticality? Criticality { get; init; }
    public ChangeType? ChangeType { get; init; }

    /// <summary>Nome exato do modulo.</summary>
    public string? Module { get; init; }

    /// <summary>So os commits desta release.</summary>
    public int? ReleaseId { get; init; }

    /// <summary>So os que ainda nao sairam em nenhuma versao ("em desenvolvimento").</summary>
    public bool Unreleased { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

/// <summary>Commit na listagem: o suficiente pra montar a linha da tabela.</summary>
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
    bool? IsBreakingChange,
    string? Summary,
    /// <summary>Release em que o commit saiu. Nulo: em desenvolvimento.</summary>
    int? ReleaseId,
    string? ReleaseTag);

/// <summary>Commit completo, com arquivos alterados, analise e anotacoes.</summary>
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
    /// <summary>Release em que o commit saiu. Nulo: em desenvolvimento.</summary>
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
    bool? ChangesDatabase,
    bool? ChangesApi,
    bool? AddsDependency,
    bool? ChangesConfig,
    bool? HasTests,
    int? ReviewEffort,
    bool IsBreakingChange,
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

/// <summary>Quantos commits foram pra fila de analise.</summary>
public sealed record QueueAnalysisResponse(int Queued);
