using System.Text.Json.Serialization;

namespace ChangeTrace.Api.Integrations.GitHub.Dtos;

/// <summary>
/// Item de GET /repos/{owner}/{repo}/commits. So os campos que usamos.
/// Diferente do CommitResponse, nao traz arquivos nem diff: isso a analise busca depois, commit a commit.
/// </summary>
public sealed class GitHubCommitListItem
{
    [JsonPropertyName("sha")]
    public string Sha { get; set; } = string.Empty;

    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }

    [JsonPropertyName("commit")]
    public GitHubCommitData Commit { get; set; } = new();

    [JsonPropertyName("parents")]
    public List<GitHubCommitParent> Parents { get; set; } = new();

    // merge so junta mudancas que ja sao analisadas nos commits que ele traz
    public bool IsMerge()
    {
        return Parents.Count > 1;
    }
}

public sealed class GitHubCommitData
{
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("author")]
    public GitHubCommitAuthor? Author { get; set; }
}

public sealed class GitHubCommitAuthor
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("date")]
    public DateTimeOffset Date { get; set; }
}

public sealed class GitHubCommitParent
{
    [JsonPropertyName("sha")]
    public string Sha { get; set; } = string.Empty;
}
