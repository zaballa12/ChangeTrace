using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgenteDocumentacao.Domain.Enums;

namespace AgenteDocumentacao.Integrations.AI.Cli;

/// <summary>
/// Analisa o commit executando o Claude Code CLI instalado na maquina.
/// Roda em modo nao interativo, com o clone local como WorkingDirectory,
/// o que permite ao Claude explorar o codigo pra buscar contexto por conta propria.
/// </summary>
public sealed class ClaudeCliProvider : IAIProvider
{
    public AiProvider Provider => AiProvider.ClaudeCli;

    // Task permite delegar ao subagent; sem Edit/Write o CLI nao altera arquivo nenhum
    private const string AllowedTools = "Task,Read,Grep,Glob";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    // npm instala claude.cmd no Windows; nos demais o executavel e claude
    private static readonly string Executable = OperatingSystem.IsWindows() ? "claude.cmd" : "claude";

    // sem BOM: o marcador no inicio do stdin chegaria como caractere estranho no prompt
    private static readonly Encoding Utf8SemBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(10);

    private readonly ILogger<ClaudeCliProvider> _logger;

    public ClaudeCliProvider(ILogger<ClaudeCliProvider> logger)
    {
        _logger = logger;
    }

    public async Task<AIResult> AnalyzeAsync(AIContext context, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(context.RepositoryLocalPath))
        {
            throw new InvalidOperationException(
                "LocalRepositoryPath nao configurado para o repositorio; o provider CLI precisa do clone local.");
        }

        if (!Directory.Exists(context.RepositoryLocalPath))
        {
            throw new DirectoryNotFoundException(
                $"LocalRepositoryPath nao encontrado: {context.RepositoryLocalPath}");
        }

        await ClaudeAgentInstaller.EnsureInstalledAsync(cancellationToken);

        var prompt = ClaudeAnalysisPrompt.Build(context);   
        var output = await RunCliAsync(prompt, context.RepositoryLocalPath, cancellationToken);

        return Parse(output);
    }

    private async Task<string> RunCliAsync(string prompt, string workingDirectory, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = Executable,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // sem isso o Windows usa a code page do console (850) e os acentos se perdem
            // nos dois sentidos: o prompt chega embaralhado e a resposta volta como "S├│"
            StandardInputEncoding = Utf8SemBom,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        startInfo.ArgumentList.Add("-p");
        startInfo.ArgumentList.Add("--output-format");
        startInfo.ArgumentList.Add("json");
        startInfo.ArgumentList.Add("--allowedTools");
        startInfo.ArgumentList.Add(AllowedTools);

        using var process = new Process { StartInfo = startInfo };

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Nao foi possivel executar '{Executable}'. O Claude Code CLI esta instalado e no PATH?", ex);
        }

        // o prompt vai pelo stdin: patch grande estoura o limite de linha de comando
        await process.StandardInput.WriteAsync(prompt);
        process.StandardInput.Close();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(Timeout);

        try
        {
            await process.WaitForExitAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao encerrar o processo do Claude CLI");
            }

            if (cancellationToken.IsCancellationRequested)
                throw;

            throw new TimeoutException($"Claude CLI excedeu {Timeout.TotalSeconds:0}s e foi encerrado.");
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Claude CLI terminou com exit code {process.ExitCode}. stderr: {Truncate(stderr)}");
        }

        if (!string.IsNullOrWhiteSpace(stderr))
        {
            _logger.LogWarning("Claude CLI escreveu em stderr: {Stderr}", Truncate(stderr));
        }

        return stdout;
    }

    /// <summary>
    /// O --output-format json devolve um envelope; o texto da analise vem no campo "result".
    /// </summary>
    private AIResult Parse(string stdout)
    {
        string? resultText;

        try
        {
            using var envelope = JsonDocument.Parse(stdout);
            resultText = envelope.RootElement.TryGetProperty("result", out var result)
                ? result.GetString()
                : null;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Saida do Claude CLI nao e JSON valido: {Truncate(stdout)}", ex);
        }

        if (string.IsNullOrWhiteSpace(resultText))
        {
            throw new InvalidOperationException($"Claude CLI nao retornou 'result': {Truncate(stdout)}");
        }

        try
        {
            return JsonSerializer.Deserialize<AIResult>(resultText, JsonOptions)
                   ?? throw new InvalidOperationException($"Analise vazia: {Truncate(resultText)}");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Analise do Claude nao veio no formato esperado: {Truncate(resultText)}", ex);
        }
    }

    private static string Truncate(string text) =>
        text.Length <= 500 ? text : text[..500] + "...";
}
