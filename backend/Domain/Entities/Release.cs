using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

/// <summary>
/// Uma versao do repositorio, espelho de uma Release do GitHub (que e a fonte da verdade).
/// Pode nascer aqui (e ser publicada no GitHub) ou la (e chegar pelo webhook).
/// Os commits dela sao o intervalo entre a tag da release anterior e a tag dela;
/// o vinculo fica em Commit.ReleaseId. Contagens e tempo de ciclo sao calculados, nao gravados.
/// </summary>
public class Release
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

    /// <summary>Id da release no GitHub. Vazio enquanto for rascunho, que existe so no ChangeTrace.</summary>
    public long? GitHubReleaseId { get; set; }

    /// <summary>Tag que marca a versao, ex: 2.26.9.1. Uma release por tag no repositorio.</summary>
    public string TagName { get; set; } = string.Empty;

    /// <summary>
    /// Branch ou commit onde a tag nasce, quando ela ainda nao existe. So importa no rascunho:
    /// depois de publicada, a tag ja aponta pra um commit fixo.
    /// </summary>
    public string? Target { get; set; }

    public string? Title { get; set; }

    public string? Notes { get; set; }

    public bool IsPrerelease { get; set; }

    public ReleaseStatus Status { get; set; } = ReleaseStatus.Draft;

    public string? AuthorLogin { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Quando foi publicada: e a data da versao.</summary>
    public DateTime? PublishedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<Commit> Commits { get; set; } = new List<Commit>();

    // hotfix: aponta pra versao principal que ele atualiza. So um nivel: a principal nao tem pai.
    // Existe so no ChangeTrace, nao vai pro GitHub
    public int? ParentReleaseId { get; set; }
    public Release? Parent { get; set; }

    // conteudo da versao gerado pela IA: nulo enquanto ninguem pediu a geracao
    public ReleaseContentStatus? ContentStatus { get; set; }

    public string? ContentError { get; set; }

    public DateTime? ContentGeneratedAt { get; set; }

    public ICollection<ReleaseContentItem> ContentItems { get; set; } = new List<ReleaseContentItem>();
}
