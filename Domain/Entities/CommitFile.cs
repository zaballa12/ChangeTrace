namespace AgenteDocumentacao.Domain.Entities;

/// <summary>
/// Arquivo alterado por um commit. Guarda so a estatistica; o patch nao e armazenado.
/// </summary>
public class CommitFile
{
    public int Id { get; set; }

    public int CommitId { get; set; }
    public Commit? Commit { get; set; }

    public string FileName { get; set; } = string.Empty;

    /// <summary>added, modified, removed, renamed, copied ou changed.</summary>
    public string Status { get; set; } = string.Empty;

    public int Additions { get; set; }
    public int Deletions { get; set; }
    public int Changes { get; set; }

    /// <summary>Preenchido so quando o arquivo foi renomeado.</summary>
    public string? PreviousFileName { get; set; }
}
