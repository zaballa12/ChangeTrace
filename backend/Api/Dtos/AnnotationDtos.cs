using System.ComponentModel.DataAnnotations;

namespace AgenteDocumentacao.Api.Dtos;

public sealed record CreateAnnotationRequest(
    [Required, MaxLength(4000)] string Content,
    [MaxLength(200)] string? Author);

public sealed record UpdateAnnotationRequest(
    [Required, MaxLength(4000)] string Content);
