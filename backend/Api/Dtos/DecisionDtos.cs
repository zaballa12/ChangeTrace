using System.ComponentModel.DataAnnotations;

namespace ChangeTrace.Api.Api.Dtos;

public sealed record DecisionResponse(
    int Id,
    DateTime DecidedAt,
    string Title,
    string? Description,
    string? Module,
    int? CommitId,
    string? CommitSha,
    string? ReleaseTag);

public sealed record SaveDecisionRequest(
    DateTime DecidedAt,
    [Required, MaxLength(500)] string Title,
    [MaxLength(4000)] string? Description,
    [MaxLength(200)] string? Module);
