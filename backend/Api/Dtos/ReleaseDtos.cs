using System.ComponentModel.DataAnnotations;
using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

/// <summary>Filtros da lista de releases. Vem da query string; todos opcionais.</summary>
public sealed class ListReleasesRequest
{
    public int? RepositoryId { get; init; }

    /// <summary>Publicadas a partir desta data. Rascunhos (sem data de publicacao) ficam de fora.</summary>
    public DateTime? From { get; init; }

    /// <summary>Publicadas ate esta data.</summary>
    public DateTime? To { get; init; }

    public ReleaseStatus? Status { get; init; }

    /// <summary>Parte da tag ou do titulo.</summary>
    public string? Search { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

/// <summary>Release na lista: o suficiente pra montar a linha da tabela.</summary>
public sealed record ReleaseListItemResponse(
    int Id,
    string TagName,
    string? Title,
    ReleaseStatus Status,
    bool IsPrerelease,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    int Commits,
    int Features,
    int Improvements,
    int Fixes,
    int BreakingChanges,
    /// <summary>Commits ainda na fila (Pending ou Processing).</summary>
    int PendingCommits);

/// <summary>Release completa, com o mini dashboard e os commits pro changelog.</summary>
public sealed record ReleaseDetailResponse(
    int Id,
    string RepositoryFullName,
    string TagName,
    /// <summary>Branch ou commit onde a tag nasce; so importa no rascunho.</summary>
    string? Target,
    string? Title,
    string? Notes,
    ReleaseStatus Status,
    bool IsPrerelease,
    string? AuthorLogin,
    DateTime CreatedAt,
    DateTime? PublishedAt,
    /// <summary>Pagina da release no GitHub. Nulo no rascunho, que so existe aqui.</summary>
    string? GitHubUrl,
    /// <summary>Tag da release anterior cadastrada: de onde comeca o intervalo.</summary>
    string? PreviousTagName,
    ReleaseSummaryResponse Summary,
    IReadOnlyList<ReleaseCommitResponse> Commits);

/// <summary>Numeros do mini dashboard da release.</summary>
public sealed record ReleaseSummaryResponse(
    int Commits,
    int AnalyzedCommits,
    int PendingCommits,
    int FailedCommits,
    /// <summary>Vieram da importacao e ainda nao foram pra fila.</summary>
    int NotAnalyzedCommits,
    int BreakingChanges,
    int Additions,
    int Deletions,
    int ChangedFiles,
    /// <summary>Data do commit mais antigo da release: comeco do tempo de ciclo.</summary>
    DateTime? FirstCommitAt,
    /// <summary>Do commit mais antigo ate a publicacao (rascunho: ate agora). Nulo sem commits.</summary>
    double? CycleTimeDays,
    IReadOnlyList<CountByChangeTypeResponse> ByChangeType,
    IReadOnlyList<CountByCriticalityResponse> ByCriticality,
    IReadOnlyList<CountByModuleResponse> TopModules,
    IReadOnlyList<CountByAuthorResponse> TopAuthors);

/// <summary>Commit da release, enxuto: a tela agrupa por tipo pra montar o changelog.</summary>
public sealed record ReleaseCommitResponse(
    int Id,
    string CommitSha,
    string Message,
    string? AuthorName,
    DateTime CommitTimestamp,
    CommitStatus Status,
    ChangeType? ChangeType,
    Criticality? Criticality,
    bool? IsBreakingChange,
    string? Summary);

/// <summary>O que ainda nao saiu em nenhuma versao: o cartao "Em desenvolvimento".</summary>
public sealed record UnreleasedSummaryResponse(
    int Commits,
    int Features,
    int Improvements,
    int Fixes,
    int BreakingChanges,
    int PendingCommits,
    /// <summary>Vieram da importacao e ainda nao foram pra fila.</summary>
    int NotAnalyzedCommits,
    DateTime? LatestCommitAt);

/// <summary>Novo rascunho de release. Fica so no ChangeTrace ate ser publicado.</summary>
public sealed record CreateReleaseRequest(
    int RepositoryId,
    [Required, MaxLength(200)] string TagName,
    /// <summary>Branch onde a tag nasce, se ela ainda nao existir. Vazio: a branch de desenvolvimento.</summary>
    [MaxLength(400)] string? Target,
    [MaxLength(500)] string? Title,
    string? Notes,
    bool IsPrerelease);

/// <summary>
/// Alteracao da release. Rascunho: tudo muda. Publicada: so titulo, notas e pre-release
/// (vao pro GitHub); tag e target sao ignorados, porque a tag publicada ja aponta pra um commit fixo.
/// </summary>
public sealed record UpdateReleaseRequest(
    [Required, MaxLength(200)] string TagName,
    [MaxLength(400)] string? Target,
    [MaxLength(500)] string? Title,
    string? Notes,
    bool IsPrerelease);

/// <summary>Pedido da previa: quais commits entrariam numa release com esta tag.</summary>
public sealed record ReleasePreviewRequest(int RepositoryId, string TagName, string? Target);

/// <summary>Previa dos commits de uma release ainda nao publicada.</summary>
public sealed record ReleasePreviewResponse(
    /// <summary>A tag ja existe no GitHub: a release usa o commit dela, e o target e ignorado.</summary>
    bool TagExists,
    /// <summary>Onde o intervalo termina: a tag, se existe; senao o target.</summary>
    string HeadRef,
    IReadOnlyList<ReleasePreviewCommitResponse> Commits);

public sealed record ReleasePreviewCommitResponse(
    string CommitSha,
    string Message,
    string? AuthorName,
    DateTime CommitTimestamp,
    /// <summary>Tipo, se o commit ja foi analisado no ChangeTrace.</summary>
    ChangeType? ChangeType,
    /// <summary>Tag da release em que o commit ja esta: ele nao muda de release.</summary>
    string? AlreadyInReleaseTag);
