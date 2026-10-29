using System.ComponentModel.DataAnnotations;

namespace ChangeTrace.Api.Api.Dtos;

public sealed record CreateAnnotationRequest(
    [Required, MaxLength(4000)] string Content,
    [MaxLength(200)] string? Author);

public sealed record UpdateAnnotationRequest(
    [Required, MaxLength(4000)] string Content);
