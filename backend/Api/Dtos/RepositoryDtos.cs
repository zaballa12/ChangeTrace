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
    string? LocalRepositoryPath,
    AiProvider AiProvider,
    string? AiModel,
    DateTime UpdatedAt);

public sealed record CreateRepositoryRequest(
    [Required] long GitHubRepositoryId,
    [Required, MaxLength(200)] string Owner,
    [Required, MaxLength(200)] string Name,
    [MaxLength(200)] string? Branch,
    [MaxLength(500)] string? GitHubToken,
    [MaxLength(500)] string? GitHubWebhookSecret,
    [MaxLength(500)] string? LocalRepositoryPath,
    AiProvider? AiProvider,
    [MaxLength(100)] string? AiModel);

public sealed record UpdateRepositoryRequest(
    [Required] long GitHubRepositoryId,
    [Required, MaxLength(200)] string Owner,
    [Required, MaxLength(200)] string Name);

/// <summary>
/// Campos de segredo nulos mantem o valor atual; string vazia limpa.
/// </summary>
public sealed record UpdateRepositorySettingsRequest(
    [Required, MaxLength(200)] string Branch,
    bool IsActive,
    [MaxLength(500)] string? GitHubToken,
    [MaxLength(500)] string? GitHubWebhookSecret,
    [MaxLength(500)] string? LocalRepositoryPath,
    [Required] AiProvider AiProvider,
    [MaxLength(100)] string? AiModel);

/// <summary>
/// Segredos do repositorio em texto. Endpoint proprio: so sai do servidor
/// quando a tela de edicao pede, nunca na listagem.
/// </summary>
public sealed record RepositorySecretsResponse(
    string? GitHubToken,
    string? GitHubWebhookSecret);
