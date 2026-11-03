using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

/// <summary>
/// Um commit do repositorio. Alem de controlar o processamento pelo Status,
/// e o registro historico permanente da mudanca.
/// </summary>
public class Commit
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

    /// <summary>Push que trouxe o commit. Nulo quando o commit veio da importacao do historico.</summary>
    public int? PushEventId { get; set; }
    public PushEvent? PushEvent { get; set; }

    /// <summary>Versao em que o commit saiu. Nulo: ainda esta em desenvolvimento.</summary>
    public int? ReleaseId { get; set; }
    public Release? Release { get; set; }

    public string CommitSha { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public string? AuthorName { get; set; }
    public string? AuthorEmail { get; set; }

    public DateTime CommitTimestamp { get; set; }
    public string? CommitUrl { get; set; }

    // totais do commit, vindos do GitHub
    public int Additions { get; set; }
    public int Deletions { get; set; }
    public int ChangedFilesCount { get; set; }

    public CommitStatus Status { get; set; } = CommitStatus.Pending;

    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public string? ErrorMessage { get; set; }

    public ICollection<CommitFile> Files { get; set; } = new List<CommitFile>();
    public CommitAnalysis? Analysis { get; set; }
    public ICollection<CommitAnnotation> Annotations { get; set; } = new List<CommitAnnotation>();
}
