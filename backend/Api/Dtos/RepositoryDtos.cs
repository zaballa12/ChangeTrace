using System.ComponentModel.DataAnnotations;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Api.Dtos;

public sealed record RepositoryResponse(
    int Id,
    long GitHubRepositoryId,
    string Owner,
    string Name,
    string FullName,
    DateTime CreatedAt,
    /// <summary>Caminho do icone, ou nulo quando nao ha imagem enviada.</summary>
    string? IconUrl,
    RepositorySettingsResponse? Settings,
    /// <summary>Quando foi feita a importacao inicial; nulo se ainda nao foi.</summary>
    DateTime? HistoryImportedAt,
    /// <summary>Importacao por meses: quantos. Nulo na importacao por versoes.</summary>
    int? HistoryImportMonths,
    /// <summary>Importacao por versoes: quantas releases vieram. Nulo na importacao por meses.</summary>
    int? HistoryImportReleases,
    int? HistoryImportedCommits)
{
    public static RepositoryResponse From(Repository repository)
    {
        string? iconUrl = null;

        if (repository.IconContent != null)
        {
            // a data no fim evita o navegador servir o icone antigo do cache
            iconUrl = $"/api/repositories/{repository.Id}/icon?v={repository.IconUpdatedAt:yyyyMMddHHmmss}";
        }

        RepositorySettingsResponse? settings = null;

        if (repository.Settings != null)
        {
            settings = RepositorySettingsResponse.From(repository.Settings);
        }

        return new RepositoryResponse(
            repository.Id,
            repository.GitHubRepositoryId,
            repository.Owner,
            repository.Name,
            repository.FullName,
            repository.CreatedAt,
            iconUrl,
            settings,
            repository.HistoryImportedAt,
            repository.HistoryImportMonths,
            repository.HistoryImportReleases,
            repository.HistoryImportedCommits);
    }
}

/// <summary>
/// Token e webhook secret nao sao devolvidos; so a indicacao de que estao preenchidos.
/// </summary>
public sealed record RepositorySettingsResponse(
    string Branch,
    bool IsActive,
    bool HasGitHubToken,
    bool HasGitHubWebhookSecret,
    AiProvider AiProvider,
    string? AiModel,
    DateTime UpdatedAt)
{
    public static RepositorySettingsResponse From(RepositorySettings settings)
    {
        return new RepositorySettingsResponse(
            settings.Branch,
            settings.IsActive,
            settings.GitHubToken != null,
            settings.GitHubWebhookSecret != null,
            settings.AiProvider,
            settings.AiModel,
            settings.UpdatedAt);
    }
}

/// <summary>
/// Repository aceita "dono/nome" ou a URL do GitHub. Id e nome oficial vem da API do GitHub;
/// Branch vazia usa a branch padrao do repositorio.
/// </summary>
public sealed record CreateRepositoryRequest(
    [Required, MaxLength(500)] string Repository,
    [MaxLength(200)] string? Branch,
    [MaxLength(500)] string? GitHubToken,
    [MaxLength(500)] string? GitHubWebhookSecret,
    AiProvider? AiProvider,
    [MaxLength(100)] string? AiModel);

/// <summary>Troca o repositorio do GitHub acompanhado. Aceita "dono/nome" ou a URL.</summary>
public sealed record UpdateRepositoryRequest(
    [Required, MaxLength(500)] string Repository);

/// <summary>
/// Campos de segredo nulos mantem o valor atual; string vazia limpa.
/// </summary>
public sealed record UpdateRepositorySettingsRequest(
    [Required, MaxLength(200)] string Branch,
    bool IsActive,
    [MaxLength(500)] string? GitHubToken,
    [MaxLength(500)] string? GitHubWebhookSecret,
    [Required] AiProvider AiProvider,
    [MaxLength(100)] string? AiModel);

/// <summary>
/// Importacao inicial. Informe um dos dois: Releases (3, 5 ou 10 ultimas versoes), quando o
/// repositorio tem releases publicadas no GitHub; ou Months (3 ou 6), quando nao tem.
/// </summary>
public sealed record ImportHistoryRequest(int? Releases, int? Months);

/// <summary>O que a tela precisa pra oferecer a importacao inicial certa.</summary>
public sealed record HistoryImportOptionsResponse(
    /// <summary>Releases publicadas no GitHub. Zero: so da pra importar por meses.</summary>
    int PublishedReleases);

/// <summary>
/// Segredos do repositorio em texto. Endpoint proprio: so sai do servidor
/// quando a tela de edicao pede, nunca na listagem.
/// </summary>
public sealed record RepositorySecretsResponse(
    string? GitHubToken,
    string? GitHubWebhookSecret)
{
    public static RepositorySecretsResponse From(RepositorySettings settings)
    {
        return new RepositorySecretsResponse(settings.GitHubToken, settings.GitHubWebhookSecret);
    }
}
