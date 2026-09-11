using AgenteDocumentacao.Domain.Enums;

namespace AgenteDocumentacao.Domain.Entities;

public class CommitQueue
{
    public int Id { get; set; }

    public int PushEventId { get; set; }
    public PushEvent? PushEvent { get; set; }

    public string CommitSha { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public string? AuthorName { get; set; }
    public string? AuthorEmail { get; set; }

    public DateTime CommitTimestamp { get; set; }
    public string? CommitUrl { get; set; }

    public CommitStatus Status { get; set; } = CommitStatus.Pending;

    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public string? ErrorMessage { get; set; }
}
