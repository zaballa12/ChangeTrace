using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Integrations.GitHub.Dtos;

namespace AgenteDocumentacao.Integrations.GitHub;

public interface IGitHubClient
{
    Task<CommitResponse?> GetCommitAsync(Repository repository, string sha, CancellationToken cancellationToken);

    /// <summary>Dados do repositorio, ou null se ele nao existe ou o token nao tem acesso.</summary>
    Task<GitHubRepositoryResponse?> GetRepositoryAsync(
        string owner, string name, string? token, CancellationToken cancellationToken);
}

public sealed class GitHubClient : IGitHubClient
{
    private readonly HttpClient _http;

    public GitHubClient(HttpClient http)
    {
        _http = http;

        // Configura o HttpClient para usar a API do GitHub
        _http.BaseAddress = new Uri("https://api.github.com/");
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("ChangeTrace");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    /// <summary>Traz o commit com os arquivos alterados e o patch de cada um.</summary>
    public async Task<CommitResponse?> GetCommitAsync(
        Repository repository, string sha, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, $"repos/{repository.Owner}/{repository.Name}/commits/{sha}");

        // adiciona o token de autenticação no header da requisição
        var token = repository.Settings?.GitHubToken;
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        // envia a requisição e lê a resposta
        using var response = await _http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<CommitResponse>(cancellationToken);
    }

    public async Task<GitHubRepositoryResponse?> GetRepositoryAsync(
        string owner, string name, string? token, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"repos/{owner}/{name}");

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await _http.SendAsync(request, cancellationToken);

        // repositorio privado sem acesso tambem volta 404; 401 e token invalido
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<GitHubRepositoryResponse>(cancellationToken);
    }
}
