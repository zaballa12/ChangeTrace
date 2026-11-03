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
        Repository repository, string branch, DateTime? since, CancellationToken cancellationToken);

    /// <summary>
    /// Commits que estao em head e nao estao em base (o "trecho" entre as duas),
    /// do mais antigo pro mais recente. Null se alguma das duas nao existir.
    /// </summary>
    Task<IReadOnlyList<GitHubCommitListItem>?> CompareCommitsAsync(
        Repository repository, string baseRef, string headRef, CancellationToken cancellationToken);

    /// <summary>Releases do repositorio, da mais recente pra mais antiga.</summary>
    Task<IReadOnlyList<GitHubReleaseResponse>> ListReleasesAsync(
        Repository repository, CancellationToken cancellationToken);

    /// <summary>Tags do repositorio, pra escolher uma existente ao criar a release.</summary>
    Task<IReadOnlyList<GitHubTagResponse>> ListTagsAsync(
        Repository repository, CancellationToken cancellationToken);

    /// <summary>Publica a release no GitHub. Se a tag nao existe, ela e criada no TargetCommitish.</summary>
    /// <exception cref="GitHubApiException">O GitHub recusou (ex: tag ja tem release, sem permissao).</exception>
    Task<GitHubReleaseResponse> CreateReleaseAsync(
        Repository repository, GitHubReleaseRequest request, CancellationToken cancellationToken);

    /// <summary>Altera a release no GitHub. Campo nulo na requisicao fica como esta.</summary>
    /// <exception cref="GitHubApiException">O GitHub recusou.</exception>
    Task<GitHubReleaseResponse> UpdateReleaseAsync(
        Repository repository, long gitHubReleaseId, GitHubReleaseRequest request, CancellationToken cancellationToken);

    /// <summary>Exclui a release no GitHub. A tag continua existindo, como quando se exclui pela tela de la.</summary>
    /// <exception cref="GitHubApiException">O GitHub recusou.</exception>
    Task DeleteReleaseAsync(Repository repository, long gitHubReleaseId, CancellationToken cancellationToken);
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
        Repository repository, string branch, DateTime? since, CancellationToken cancellationToken)
    {
        const int pageSize = 100;

        var commits = new List<GitHubCommitListItem>();
        var page = 1;

        // o GitHub devolve no maximo 100 por pagina: busca ate vir uma pagina incompleta
        while (true)
        {
            var url = $"repos/{repository.Owner}/{repository.Name}/commits" +
                      $"?sha={Uri.EscapeDataString(branch)}" +
                      $"&per_page={pageSize}&page={page}";

            // sem since: o historico inteiro da branch
            if (since != null)
            {
                url += $"&since={since.Value.ToUniversalTime():yyyy-MM-ddTHH:mm:ssZ}";
            }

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

    public async Task<IReadOnlyList<GitHubReleaseResponse>> ListReleasesAsync(
        Repository repository, CancellationToken cancellationToken)
    {
        var url = $"repos/{repository.Owner}/{repository.Name}/releases";

        return await GetAllPagesAsync<GitHubReleaseResponse>(repository, url, cancellationToken);
    }

    public async Task<IReadOnlyList<GitHubTagResponse>> ListTagsAsync(
        Repository repository, CancellationToken cancellationToken)
    {
        var url = $"repos/{repository.Owner}/{repository.Name}/tags";

        return await GetAllPagesAsync<GitHubTagResponse>(repository, url, cancellationToken);
    }

    public async Task<GitHubReleaseResponse> CreateReleaseAsync(
        Repository repository, GitHubReleaseRequest request, CancellationToken cancellationToken)
    {
        var url = $"repos/{repository.Owner}/{repository.Name}/releases";

        using var message = CreateRequest(repository, HttpMethod.Post, url);
        message.Content = JsonContent.Create(request);

        return await SendReleaseWriteAsync(message, cancellationToken);
    }

    public async Task<GitHubReleaseResponse> UpdateReleaseAsync(
        Repository repository, long gitHubReleaseId, GitHubReleaseRequest request, CancellationToken cancellationToken)
    {
        var url = $"repos/{repository.Owner}/{repository.Name}/releases/{gitHubReleaseId}";

        using var message = CreateRequest(repository, HttpMethod.Patch, url);
        message.Content = JsonContent.Create(request);

        return await SendReleaseWriteAsync(message, cancellationToken);
    }

    public async Task DeleteReleaseAsync(
        Repository repository, long gitHubReleaseId, CancellationToken cancellationToken)
    {
        var url = $"repos/{repository.Owner}/{repository.Name}/releases/{gitHubReleaseId}";

        using var message = CreateRequest(repository, HttpMethod.Delete, url);
        using var response = await _http.SendAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await GitHubApiException.FromResponseAsync(response, cancellationToken);
        }
    }

    /// <summary>Envia criacao ou edicao de release e devolve a release como ficou no GitHub.</summary>
    private async Task<GitHubReleaseResponse> SendReleaseWriteAsync(
        HttpRequestMessage message, CancellationToken cancellationToken)
    {
        using var response = await _http.SendAsync(message, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await GitHubApiException.FromResponseAsync(response, cancellationToken);
        }

        var release = await response.Content.ReadFromJsonAsync<GitHubReleaseResponse>(cancellationToken);

        if (release == null)
        {
            throw new InvalidOperationException("O GitHub nao devolveu a release.");
        }

        return release;
    }

    /// <summary>GET de uma lista paginada: busca de 100 em 100 ate vir uma pagina incompleta.</summary>
    private async Task<IReadOnlyList<T>> GetAllPagesAsync<T>(
        Repository repository, string url, CancellationToken cancellationToken)
    {
        const int pageSize = 100;

        var all = new List<T>();
        var page = 1;

        while (true)
        {
            using var request = CreateRequest(repository, $"{url}?per_page={pageSize}&page={page}");
            using var response = await _http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var items = await response.Content.ReadFromJsonAsync<List<T>>(cancellationToken);

            if (items == null || items.Count == 0)
            {
                break;
            }

            all.AddRange(items);

            if (items.Count < pageSize)
            {
                break;
            }

            page++;
        }

        return all;
    }

    /// <summary>GET autenticado com o token do repositorio, quando houver.</summary>
    private static HttpRequestMessage CreateRequest(Repository repository, string url)
    {
        return CreateRequest(repository, HttpMethod.Get, url);
    }

    /// <summary>Requisicao autenticada com o token do repositorio, quando houver.</summary>
    private static HttpRequestMessage CreateRequest(Repository repository, HttpMethod method, string url)
    {
        var request = new HttpRequestMessage(method, url);

        var token = repository.Settings?.GitHubToken;
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }
}
