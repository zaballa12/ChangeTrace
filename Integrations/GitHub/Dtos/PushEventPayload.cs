using System.Text.Json.Serialization;

namespace AgenteDocumentacao.Integrations.GitHub.Dtos;

/// <summary>
/// Corpo do webhook de push do GitHub. Só os campos que usamos.
/// </summary>
public sealed class PushEventPayload
{
    [JsonPropertyName("ref")]
    public string Ref { get; set; } = string.Empty;

    [JsonPropertyName("before")]
    public string? Before { get; set; }

    [JsonPropertyName("after")]
    public string? After { get; set; }

    [JsonPropertyName("base_ref")]
    public string? BaseRef { get; set; }

    [JsonPropertyName("compare")]
    public string? Compare { get; set; }

    [JsonPropertyName("created")]
    public bool Created { get; set; }

    [JsonPropertyName("deleted")]
    public bool Deleted { get; set; }

    [JsonPropertyName("forced")]
    public bool Forced { get; set; }

    [JsonPropertyName("repository")]
    public RepositoryDto? Repository { get; set; }

    [JsonPropertyName("pusher")]
    public GitUserDto? Pusher { get; set; }

    [JsonPropertyName("sender")]
    public SenderDto? Sender { get; set; }

    [JsonPropertyName("commits")]
    public List<PushCommitDto> Commits { get; set; } = new();

    [JsonPropertyName("head_commit")]
    public PushCommitDto? HeadCommit { get; set; }
}

public sealed class RepositoryDto
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("full_name")]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("default_branch")]
    public string? DefaultBranch { get; set; }
}

public sealed class PushCommitDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; set; }

    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("tree_id")]
    public string? TreeId { get; set; }

    /// <summary>Se o commit já veio em algum push anterior, vem false.</summary>
    [JsonPropertyName("distinct")]
    public bool Distinct { get; set; }

    [JsonPropertyName("author")]
    public GitUserDto? Author { get; set; }

    [JsonPropertyName("committer")]
    public GitUserDto? Committer { get; set; }

    // máximo de 3000 arquivos reportados por commit
    [JsonPropertyName("added")]
    public List<string> Added { get; set; } = new();

    [JsonPropertyName("modified")]
    public List<string> Modified { get; set; } = new();

    [JsonPropertyName("removed")]
    public List<string> Removed { get; set; } = new();
}

/// <summary>Autor/committer/pusher — o GitHub usa o mesmo formato nos três.</summary>
public sealed class GitUserDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string? Email { get; set; }

    [JsonPropertyName("username")]
    public string? Username { get; set; }

    [JsonPropertyName("date")]
    public string? Date { get; set; }
}

public sealed class SenderDto
{
    [JsonPropertyName("login")]
    public string Login { get; set; } = string.Empty;

    [JsonPropertyName("id")]
    public long Id { get; set; }
}
