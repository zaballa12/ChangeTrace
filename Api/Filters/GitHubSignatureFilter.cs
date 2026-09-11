using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AgenteDocumentacao.Api.Filters;

/// <summary>
/// Valida o header X-Hub-Signature-256 do GitHub.
/// Roda antes do model binding, entao le o body cru e rebobina pro controller conseguir ler depois.
/// </summary>
public sealed class GitHubSignatureFilter : IAsyncAuthorizationFilter
{
    private const string SignatureHeader = "X-Hub-Signature-256";

    private readonly string? _secret;
    private readonly ILogger<GitHubSignatureFilter> _logger;

    public GitHubSignatureFilter(IConfiguration configuration, ILogger<GitHubSignatureFilter> logger)
    {
        _secret = configuration["GitHub:WebhookSecret"];
        _logger = logger;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (string.IsNullOrEmpty(_secret))
        {
            _logger.LogError("GitHub:WebhookSecret nao configurado");
            context.Result = new StatusCodeResult(StatusCodes.Status500InternalServerError);
            return;
        }

        var request = context.HttpContext.Request;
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

        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(_secret), buffer.ToArray());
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
}
