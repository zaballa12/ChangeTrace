namespace AgenteDocumentacao.Domain.Entities;

public class PushEvent
{
    public int Id { get; set; }

    public long RepositoryId { get; set; }
    public string RepositoryName { get; set; } = string.Empty;
    public string RepositoryFullName { get; set; } = string.Empty;

    public string Ref { get; set; } = string.Empty;
    public string? BeforeSha { get; set; }
    public string? AfterSha { get; set; }

    public string? PusherName { get; set; }
    public string? SenderLogin { get; set; }

    public bool IsCreated { get; set; }
    public bool IsDeleted { get; set; }
    public bool IsForced { get; set; }

    public string? CompareUrl { get; set; }

    public DateTime ReceivedAt { get; set; }

    public ICollection<CommitQueue> Commits { get; set; } = new List<CommitQueue>();
}
