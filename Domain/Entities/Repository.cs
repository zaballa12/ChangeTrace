namespace AgenteDocumentacao.Domain.Entities;

/// <summary>
/// Repositorio do GitHub acompanhado pelo ChangeTrace.
/// E o eixo principal de navegacao: commits, analises e changelog pertencem a um repositorio.
/// Guarda so o cadastro; a configuracao fica em RepositorySettings.
/// </summary>
public class Repository
{
    public int Id { get; set; }

    /// <summary>Id do repositorio no GitHub. E por ele que o webhook identifica o repositorio.</summary>
    public long GitHubRepositoryId { get; set; }

    public string Owner { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    /// <summary>Como esse repositorio deve ser processado.</summary>
    public RepositorySettings? Settings { get; set; }

    public ICollection<PushEvent> PushEvents { get; set; } = new List<PushEvent>();
    public ICollection<Commit> Commits { get; set; } = new List<Commit>();
}
