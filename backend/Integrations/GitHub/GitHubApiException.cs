using System.Net;
using System.Text.Json;

namespace ChangeTrace.Api.Integrations.GitHub;

/// <summary>
/// O GitHub recusou uma escrita (criar, editar ou excluir release). Traz o status e a mensagem
/// que o GitHub devolveu, pra quem chamou decidir o que mostrar ao usuario.
/// </summary>
public sealed class GitHubApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public GitHubApiException(HttpStatusCode statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    /// Monta a excecao a partir da resposta. O GitHub responde { "message": "...", "errors": [ { "code": "..." } ] }:
    /// a mensagem geral vem em "message" e o detalhe (ex: "already_exists") em errors[].code.
    /// </summary>
    public static async Task<GitHubApiException> FromResponseAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var message = $"GitHub respondeu {(int)response.StatusCode}";

        try
        {
            using var json = JsonDocument.Parse(body);

            if (json.RootElement.TryGetProperty("message", out var generalMessage))
            {
                message = generalMessage.GetString() ?? message;
            }

            if (json.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array)
            {
                var codes = new List<string>();

                foreach (var error in errors.EnumerateArray())
                {
                    if (error.TryGetProperty("code", out var code) && code.GetString() != null)
                    {
                        codes.Add(code.GetString()!);
                    }
                }

                if (codes.Count > 0)
                {
                    message = $"{message} ({string.Join(", ", codes)})";
                }
            }
        }
        catch (JsonException)
        {
            // corpo que nao e JSON: fica so o status
        }

        return new GitHubApiException(response.StatusCode, message);
    }
}
