using System.ComponentModel.DataAnnotations;
using AgenteDocumentacao.Domain.Enums;

namespace AgenteDocumentacao.Api.Dtos;

public sealed record RepositoryResponse(
    int Id,
    long GitHubRepositoryId,
    string Owner,
    string Name,
    string FullName,
    DateTime CreatedAt,
    /// <summary>Caminho do icone, ou nulo quando nao ha imagem enviada.</summary>
    string? IconUrl,
    RepositorySettingsResponse? Settings);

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
    DateTime UpdatedAt);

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
/// Segredos do repositorio em texto. Endpoint proprio: so sai do servidor
/// quando a tela de edicao pede, nunca na listagem.
/// </summary>
public sealed record RepositorySecretsResponse(
    string? GitHubToken,
    string? GitHubWebhookSecret);
