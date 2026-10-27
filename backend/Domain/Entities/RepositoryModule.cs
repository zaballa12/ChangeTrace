namespace AgenteDocumentacao.Domain.Entities;

/// <summary>Modulo oficial do repositorio, usado pra classificar os commits.</summary>
public class RepositoryModule
{
    public int Id { get; set; }

    public int RepositoryContextId { get; set; }
    public RepositoryContext? RepositoryContext { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Pastas que pertencem ao modulo, relativas a raiz do repositorio.</summary>
    public List<string> Paths { get; set; } = [];
}
