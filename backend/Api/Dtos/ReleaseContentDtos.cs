using System.ComponentModel.DataAnnotations;
using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

public sealed record ReleaseContentResponse(
    string TagName,
    ReleaseContentStatus? Status,
    string? Error,
    DateTime? GeneratedAt,
    IReadOnlyList<ReleaseContentItemResponse> Items,
    IReadOnlyList<ReleaseContentAttentionCommitResponse> AttentionCommits);

public sealed record ReleaseContentItemResponse(
    int Id,
    int Number,
    ReleaseContentSection Section,
    ReleaseContentAudience Audience,
    string? Module,
    string Title,
    string? CustomerText,
    string TechnicalText,
    bool IsHighlight,
    IReadOnlyList<ReleaseContentItemCommitResponse> Commits);

public sealed record ReleaseContentItemCommitResponse(int Id, string CommitSha, string Message, string? Tickets);

public sealed record UpdateReleaseContentItemRequest(
    [Required, MaxLength(300)] string Title,
    [Required, MaxLength(4000)] string Description,
    bool IsHighlight);

public sealed record ReleaseContentAttentionCommitResponse(
    int Id,
    string CommitSha,
    string Message,
    bool ChangesDatabase,
    bool ChangesApi,
    bool ChangesConfig,
    bool AddsDependency);
