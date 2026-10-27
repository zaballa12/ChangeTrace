using System.Text.Json.Serialization;

namespace AgenteDocumentacao.Integrations.GitHub.Dtos;

/// <summary>
/// Resposta de GET /repos/{owner}/{repo}. So os campos que usamos.
/// </summary>
public sealed class GitHubRepositoryResponse
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("full_name")]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("default_branch")]
    public string DefaultBranch { get; set; } = "main";

    [JsonPropertyName("owner")]
    public GitHubOwnerDto Owner { get; set; } = new();
}

public sealed class GitHubOwnerDto
{
    [JsonPropertyName("login")]
    public string Login { get; set; } = string.Empty;
}
