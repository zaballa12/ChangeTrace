using System.Net.Http.Headers;
using System.Net.Http.Json;
using AgenteDocumentacao.Integrations.GitHub.Dtos;

namespace AgenteDocumentacao.Integrations.GitHub;

public interface IGitHubClient
{
    Task<CommitResponse?> GetCommitAsync(string sha, CancellationToken cancellationToken);
}

public sealed class GitHubClient : IGitHubClient
{
    private readonly HttpClient _http;
    private readonly string _owner;
    private readonly string _repo;

    public GitHubClient(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _owner = configuration["GitHub:Owner"] ?? string.Empty;
        _repo = configuration["GitHub:Repo"] ?? string.Empty;

        _http.BaseAddress = new Uri("https://api.github.com/");
        // a API do GitHub recusa requisicao sem User-Agent
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("AgenteDocumentacao");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

        var token = configuration["GitHub:Token"];
        if (!string.IsNullOrEmpty(token))
        {
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    /// <summary>Traz o commit com os arquivos alterados e o patch de cada um.</summary>
    public async Task<CommitResponse?> GetCommitAsync(string sha, CancellationToken cancellationToken)
    {
        return await _http.GetFromJsonAsync<CommitResponse>(
            $"repos/{_owner}/{_repo}/commits/{sha}", cancellationToken);
    }
}
