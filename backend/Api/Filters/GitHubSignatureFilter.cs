using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgenteDocumentacao.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Api.Filters;

/// <summary>
/// Valida o header X-Hub-Signature-256 do GitHub.
/// Roda antes do model binding, entao le o body cru e rebobina pro controller conseguir ler depois.
/// O secret e por repositorio, entao o id do repositorio e extraido do proprio body.
/// </summary>
public sealed class GitHubSignatureFilter : IAsyncAuthorizationFilter
{
    private const string SignatureHeader = "X-Hub-Signature-256";

    private readonly AppDbContext _db;
    private readonly ILogger<GitHubSignatureFilter> _logger;

    public GitHubSignatureFilter(AppDbContext db, ILogger<GitHubSignatureFilter> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        var cancellationToken = context.HttpContext.RequestAborted;

        var receivedSignature = request.Headers[SignatureHeader].ToString();
        if (string.IsNullOrEmpty(receivedSignature))
        {
            _logger.LogWarning("Requisicao sem o header {Header}", SignatureHeader);
            context.Result = new UnauthorizedResult();
            return;
        }

        // EnableBuffering permite ler o body agora e o model binder ler de novo depois
        request.EnableBuffering();
        using var buffer = new MemoryStream();
        await request.Body.CopyToAsync(buffer);
        request.Body.Position = 0;
        var body = buffer.ToArray();

        var gitHubRepositoryId = ReadRepositoryId(body);
        if (gitHubRepositoryId is null)
        {
            _logger.LogWarning("Payload sem repository.id");
            context.Result = new BadRequestResult();
            return;
        }

        var secret = await _db.RepositorySettings
            .Where(x => x.Repository!.GitHubRepositoryId == gitHubRepositoryId)
            .Select(x => x.GitHubWebhookSecret)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrEmpty(secret))
        {
            _logger.LogWarning("Sem secret para o repositorio {GitHubRepositoryId}", gitHubRepositoryId);
            context.Result = new UnauthorizedResult();
            return;
        }

        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
        var expectedSignature = "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();

        // Comparacao em tempo fixo pra evitar ataques de timing
        var valid = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedSignature),
            Encoding.UTF8.GetBytes(receivedSignature));

        if (!valid)
        {
            _logger.LogWarning("Assinatura invalida no webhook do GitHub");
            context.Result = new UnauthorizedResult();
        }
    }

    private static long? ReadRepositoryId(byte[] body)
    {
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.TryGetProperty("repository", out var repository) &&
                repository.TryGetProperty("id", out var id))
            {
                return id.GetInt64();
            }
        }
        catch (JsonException)
        {
            // payload invalido cai no retorno nulo
        }

        return null;
    }
}
