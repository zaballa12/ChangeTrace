using System.Text.Json.Serialization;

namespace ChangeTrace.Api.Integrations.GitHub.Dtos;

/// <summary>
/// Corpo do webhook "release" do GitHub. So os campos que usamos.
/// Action: created, published, edited, deleted, prereleased, released ou unpublished.
/// </summary>
public sealed class ReleaseEventPayload
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = string.Empty;

    [JsonPropertyName("release")]
    public GitHubReleaseResponse Release { get; set; } = new();

    [JsonPropertyName("repository")]
    public RepositoryDto? Repository { get; set; }
}
