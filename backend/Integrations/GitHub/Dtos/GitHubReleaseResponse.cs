using System.Text.Json.Serialization;

namespace ChangeTrace.Api.Integrations.GitHub.Dtos;

/// <summary>
/// Uma Release do GitHub, como vem da API (GET/POST/PATCH /repos/{owner}/{repo}/releases)
/// e do webhook "release". So os campos que usamos.
/// </summary>
public sealed class GitHubReleaseResponse
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("tag_name")]
    public string TagName { get; set; } = string.Empty;

    /// <summary>Branch ou commit onde a tag foi criada.</summary>
    [JsonPropertyName("target_commitish")]
    public string? TargetCommitish { get; set; }

    /// <summary>Titulo da release.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>Notas, em Markdown.</summary>
    [JsonPropertyName("body")]
    public string? Body { get; set; }

    [JsonPropertyName("draft")]
    public bool Draft { get; set; }

    [JsonPropertyName("prerelease")]
    public bool Prerelease { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Nulo enquanto for rascunho no GitHub.</summary>
    [JsonPropertyName("published_at")]
    public DateTimeOffset? PublishedAt { get; set; }

    [JsonPropertyName("author")]
    public GitHubUserDto? Author { get; set; }

    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }
}

public sealed class GitHubUserDto
{
    [JsonPropertyName("login")]
    public string Login { get; set; } = string.Empty;
}

/// <summary>
/// Corpo de criacao e edicao de release (POST e PATCH). Campo nulo nao vai no JSON:
/// na edicao, o que nao for enviado continua como esta no GitHub.
/// </summary>
public sealed class GitHubReleaseRequest
{
    [JsonPropertyName("tag_name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TagName { get; set; }

    /// <summary>Onde criar a tag, se ela ainda nao existir. Ignorado pelo GitHub se a tag ja existe.</summary>
    [JsonPropertyName("target_commitish")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TargetCommitish { get; set; }

    [JsonPropertyName("name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; set; }

    [JsonPropertyName("body")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Body { get; set; }

    [JsonPropertyName("prerelease")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Prerelease { get; set; }

    /// <summary>false publica um rascunho que ja existe no GitHub (release despublicada la).</summary>
    [JsonPropertyName("draft")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Draft { get; set; }
}

/// <summary>Item de GET /repos/{owner}/{repo}/tags.</summary>
public sealed class GitHubTagResponse
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("commit")]
    public GitHubTagCommit Commit { get; set; } = new();
}

public sealed class GitHubTagCommit
{
    [JsonPropertyName("sha")]
    public string Sha { get; set; } = string.Empty;
}
