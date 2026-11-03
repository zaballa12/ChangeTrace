namespace ChangeTrace.Api.Domain.Entities;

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

    // importacao inicial: so pode ser feita uma vez; preenchido quando ela acontece.
    // Por versoes (HistoryImportReleases) quando o repositorio tem releases no GitHub;
    // senao por meses (HistoryImportMonths)
    public DateTime? HistoryImportedAt { get; set; }
    public int? HistoryImportMonths { get; set; }
    public int? HistoryImportReleases { get; set; }
    public int? HistoryImportedCommits { get; set; }

    // icone do repositorio, servido por GET /api/repositories/{id}/icon
    public byte[]? IconContent { get; set; }
    public string? IconContentType { get; set; }
    public DateTime? IconUpdatedAt { get; set; }

    /// <summary>Como esse repositorio deve ser processado.</summary>
    public RepositorySettings? Settings { get; set; }

    /// <summary>O que a IA sabe do repositorio: resumo, modulos e instrucoes.</summary>
    public RepositoryContext? Context { get; set; }

    public ICollection<PushEvent> PushEvents { get; set; } = new List<PushEvent>();
    public ICollection<Commit> Commits { get; set; } = new List<Commit>();
    public ICollection<Release> Releases { get; set; } = new List<Release>();
}
