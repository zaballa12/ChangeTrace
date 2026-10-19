using AgenteDocumentacao.Domain.Enums;

namespace AgenteDocumentacao.Api.Dtos;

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
    string? Summary);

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
    DateTime? UpdatedAt);
