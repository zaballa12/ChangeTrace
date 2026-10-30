using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

/// <summary>
/// Uma versao do repositorio. Os commits dela sao o trecho entre o marcador dela
/// (branch ou tag) e o da release anterior; o vinculo fica em Commit.ReleaseId.
/// Contagens e tempo de ciclo sao calculados a partir dos commits, nao ficam gravados.
/// </summary>
public class Release
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

    /// <summary>A versao, ex: 2.26.9.1. Unica por repositorio.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Como a release foi criada.</summary>
    public ReleaseSource Source { get; set; }

    /// <summary>Nome da branch ou da tag que marca a versao. Vazio na release manual.</summary>
    public string? Ref { get; set; }

    public ReleaseStatus Status { get; set; } = ReleaseStatus.InPreparation;

    /// <summary>Quando a branch ou tag nasceu, ou quando a release foi criada na tela.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Quando foi pra producao. Marcada na tela.</summary>
    public DateTime? PublishedAt { get; set; }

    public ICollection<Commit> Commits { get; set; } = new List<Commit>();
}
