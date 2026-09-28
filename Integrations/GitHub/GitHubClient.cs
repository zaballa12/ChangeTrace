using System.Net.Http.Headers;
using System.Net.Http.Json;
using AgenteDocumentacao.Integrations.GitHub.Dtos;
using AgenteDocumentacao.Services;

namespace AgenteDocumentacao.Integrations.GitHub;

public interface IGitHubClient
{
    Task<CommitResponse?> GetCommitAsync(string sha, CancellationToken cancellationToken);
}

public sealed class GitHubClient : IGitHubClient
{
    private readonly HttpClient _http;
    private readonly ISettingsService _settings;

    public GitHubClient(HttpClient http, ISettingsService settings)
    {
        _http = http;
        _settings = settings;

        // Configura o HttpClient para usar a API do GitHub
        _http.BaseAddress = new Uri("https://api.github.com/");
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("ChangeTrace");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    /// <summary>Traz o commit com os arquivos alterados e o patch de cada um.</summary>
    public async Task<CommitResponse?> GetCommitAsync(string sha, CancellationToken cancellationToken)
    {
        var settings = await _settings.GetAsync(cancellationToken);

        // o token vem do banco, entao vai por requisicao e nao no DefaultRequestHeaders
        using var request = new HttpRequestMessage(
            HttpMethod.Get, $"repos/{settings.GitHubOwner}/{settings.GitHubRepo}/commits/{sha}");

        if (!string.IsNullOrEmpty(settings.GitHubToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.GitHubToken);
        }

        using var response = await _http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<CommitResponse>(cancellationToken);
    }
}
