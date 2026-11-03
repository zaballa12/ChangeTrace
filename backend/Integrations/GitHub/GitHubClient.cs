using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Integrations.GitHub.Dtos;

namespace ChangeTrace.Api.Integrations.GitHub;

public interface IGitHubClient
{
    Task<CommitResponse?> GetCommitAsync(Repository repository, string sha, CancellationToken cancellationToken);

    /// <summary>Dados do repositorio, ou null se ele nao existe ou o token nao tem acesso.</summary>
    Task<GitHubRepositoryResponse?> GetRepositoryAsync(
        string owner, string name, string? token, CancellationToken cancellationToken);

    /// <summary>Commits da branch desde a data informada, do mais recente pro mais antigo.</summary>
    Task<IReadOnlyList<GitHubCommitListItem>> ListCommitsAsync(
        Repository repository, string branch, DateTime since, CancellationToken cancellationToken);

    /// <summary>
    /// Commits que estao em head e nao estao em base (o "trecho" entre as duas),
    /// do mais antigo pro mais recente. Null se alguma das duas nao existir.
    /// </summary>
    Task<IReadOnlyList<GitHubCommitListItem>?> CompareCommitsAsync(
        Repository repository, string baseRef, string headRef, CancellationToken cancellationToken);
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

    public async Task<IReadOnlyList<GitHubCommitListItem>> ListCommitsAsync(
        Repository repository, string branch, DateTime since, CancellationToken cancellationToken)
    {
        const int pageSize = 100;

        var commits = new List<GitHubCommitListItem>();
        var page = 1;

        // o GitHub devolve no maximo 100 por pagina: busca ate vir uma pagina incompleta
        while (true)
        {
            var url = $"repos/{repository.Owner}/{repository.Name}/commits" +
                      $"?sha={Uri.EscapeDataString(branch)}" +
                      $"&since={since.ToUniversalTime():yyyy-MM-ddTHH:mm:ssZ}" +
                      $"&per_page={pageSize}&page={page}";

            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            var token = repository.Settings?.GitHubToken;
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            using var response = await _http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var items = await response.Content.ReadFromJsonAsync<List<GitHubCommitListItem>>(cancellationToken);

            if (items == null || items.Count == 0)
            {
                break;
            }

            commits.AddRange(items);

            if (items.Count < pageSize)
            {
                break;
            }

            page++;
        }

        return commits;
    }

    public async Task<IReadOnlyList<GitHubCommitListItem>?> CompareCommitsAsync(
        Repository repository, string baseRef, string headRef, CancellationToken cancellationToken)
    {
        const int pageSize = 100;

        var commits = new List<GitHubCommitListItem>();
        var page = 1;

        // a lista de commits do compare tambem e paginada
        while (true)
        {
            var url = $"repos/{repository.Owner}/{repository.Name}/compare/" +
                      $"{Uri.EscapeDataString(baseRef)}...{Uri.EscapeDataString(headRef)}" +
                      $"?per_page={pageSize}&page={page}";

            using var request = CreateRequest(repository, url);
            using var response = await _http.SendAsync(request, cancellationToken);

            // branch apagada ou inexistente
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            var compare = await response.Content.ReadFromJsonAsync<GitHubCompareResponse>(cancellationToken);

            if (compare == null || compare.Commits.Count == 0)
            {
                break;
            }

            commits.AddRange(compare.Commits);

            if (compare.Commits.Count < pageSize)
            {
                break;
            }

            page++;
        }

        return commits;
    }

    /// <summary>GET autenticado com o token do repositorio, quando houver.</summary>
    private static HttpRequestMessage CreateRequest(Repository repository, string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);

        var token = repository.Settings?.GitHubToken;
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }
}
