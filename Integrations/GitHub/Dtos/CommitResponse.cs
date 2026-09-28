using System.Text.Json.Serialization;

namespace AgenteDocumentacao.Integrations.GitHub.Dtos;

/// <summary>
/// Resposta de GET /repos/{owner}/{repo}/commits/{sha}. So os campos que usamos.
/// </summary>
public sealed class CommitResponse
{
    [JsonPropertyName("sha")]
    public string Sha { get; set; } = string.Empty;

    [JsonPropertyName("html_url")]
    public string? HtmlUrl { get; set; }

    [JsonPropertyName("files")]
    public List<CommitFileDto> Files { get; set; } = new();
}

public sealed class CommitFileDto
{
    [JsonPropertyName("filename")]
    public string Filename { get; set; } = string.Empty;

    /// <summary>added, modified, removed, renamed, copied, changed ou unchanged.</summary>
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("additions")]
    public int Additions { get; set; }

    [JsonPropertyName("deletions")]
    public int Deletions { get; set; }

    /// <summary>O diff em si. Vem nulo em arquivo binario ou muito grande.</summary>
    [JsonPropertyName("patch")]
    public string? Patch { get; set; }

    /// <summary>Preenchido so quando o status e renamed.</summary>
    [JsonPropertyName("previous_filename")]
    public string? PreviousFilename { get; set; }
}
