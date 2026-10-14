namespace AgenteDocumentacao.Domain.Entities;

/// <summary>
/// Anotacao manual feita por uma pessoa sobre o commit.
/// </summary>
public class CommitAnnotation
{
    public int Id { get; set; }

    public int CommitId { get; set; }
    public Commit? Commit { get; set; }

    public string Content { get; set; } = string.Empty;
    public string? Author { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
