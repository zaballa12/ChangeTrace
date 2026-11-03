using System.Text.Json.Serialization;

namespace ChangeTrace.Api.Integrations.GitHub.Dtos;

/// <summary>
/// Resposta de GET /repos/{owner}/{repo}/compare/{base}...{head}. So os campos que usamos.
/// Commits: os que estao em head e nao estao em base, do mais antigo pro mais recente.
/// </summary>
public sealed class GitHubCompareResponse
{
    [JsonPropertyName("commits")]
    public List<GitHubCommitListItem> Commits { get; set; } = new();
}
