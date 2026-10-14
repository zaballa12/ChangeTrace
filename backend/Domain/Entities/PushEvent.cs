namespace AgenteDocumentacao.Domain.Entities;

public class PushEvent
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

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

    public ICollection<Commit> Commits { get; set; } = new List<Commit>();
}
