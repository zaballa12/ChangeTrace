namespace ChangeTrace.Api.Domain.Entities;

public class Repository
{
    public int Id { get; set; }

    /// <summary>Id do repositorio no GitHub. E por ele que o webhook identifica o repositorio.</summary>
    public long GitHubRepositoryId { get; set; }

    public string Owner { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    // importacao inicial: so pode ser feita uma vez; preenchido quando ela acontece
    public DateTime? HistoryImportedAt { get; set; }
    public int? HistoryImportReleases { get; set; }
    public int? HistoryImportedCommits { get; set; }

    // icone do repositorio, servido por GET /api/repositories/{id}/icon
    public byte[]? IconContent { get; set; }
    public string? IconContentType { get; set; }
    public DateTime? IconUpdatedAt { get; set; }

    public RepositorySettings? Settings { get; set; }

    public RepositoryContext? Context { get; set; }

    public ICollection<PushEvent> PushEvents { get; set; } = new List<PushEvent>();
    public ICollection<Commit> Commits { get; set; } = new List<Commit>();
    public ICollection<Release> Releases { get; set; } = new List<Release>();
}
