namespace ChangeTrace.Api.Integrations.AI.Contracts;

/// <summary>
/// O que vai pra IA na analise de um commit.
/// Montado pelo CommitAnalyzer a partir do commit, do detalhe vindo do GitHub e do contexto do repositorio.
/// </summary>
public sealed class CommitAnalysisInput
{
    public int RepositoryId { get; init; }
    public required string RepositoryFullName { get; init; }

    /// <summary>Copia do codigo no estado do commit analisado. Usado pelos providers CLI.</summary>
    public string? CodePath { get; init; }

    // contexto do repositorio (RepositoryContext): o que a IA ja sabe antes de olhar o commit
    public string? SystemSummary { get; init; }
    public IReadOnlyList<CommitAnalysisInputModule> Modules { get; init; } = new List<CommitAnalysisInputModule>();
    public string? AdditionalInstructions { get; init; }

    public required string CommitSha { get; init; }
    public required string CommitMessage { get; init; }

    public string? AuthorName { get; init; }
    public DateTime CommitTimestamp { get; init; }

    public IReadOnlyList<CommitAnalysisInputFile> Files { get; init; } = new List<CommitAnalysisInputFile>();
}

/// <summary>Modulo oficial do repositorio, como a IA recebe.</summary>
public sealed class CommitAnalysisInputModule
{
    public required string Name { get; init; }
    public string? Description { get; init; }
    public IReadOnlyList<string> Paths { get; init; } = new List<string>();
}

/// <summary>Arquivo alterado no commit.</summary>
public sealed class CommitAnalysisInputFile
{
    public required string FileName { get; init; }
    public required string Status { get; init; }

    public int Additions { get; init; }
    public int Deletions { get; init; }

    /// <summary>Diff do arquivo. Providers de API precisam dele; providers CLI leem o codigo.</summary>
    public string? Patch { get; init; }
}
