namespace AgenteDocumentacao.Integrations.AI;

/// <summary>
/// Tudo que um provider precisa pra analisar um commit.
/// Montado pelo CommitAnalyzer a partir do commit e do detalhe vindo do GitHub.
/// </summary>
public sealed class AIContext
{
    public int RepositoryId { get; init; }
    public required string RepositoryFullName { get; init; }

    // contexto do repositorio (RepositoryContext): o que a IA ja sabe antes de olhar o commit
    public string? SystemSummary { get; init; }
    public IReadOnlyList<AIContextModule> Modules { get; init; } = [];
    public string? AdditionalInstructions { get; init; }

    /// <summary>Copia do codigo no estado do commit analisado. Usado pelos providers CLI.</summary>
    public string? RepositoryLocalPath { get; init; }

    public required string CommitSha { get; init; }
    public required string CommitMessage { get; init; }

    public string? AuthorName { get; init; }
    public DateTime CommitTimestamp { get; init; }

    public IReadOnlyList<AIContextFile> Files { get; init; } = [];
}

public sealed class AIContextModule
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = [];
}

public sealed class AIContextFile
{
    public required string FileName { get; init; }
    public required string Status { get; init; }

    public int Additions { get; init; }
    public int Deletions { get; init; }

    /// <summary>Diff do arquivo. Providers de API precisam dele; providers CLI leem o repositorio.</summary>
    public string? Patch { get; init; }
}
