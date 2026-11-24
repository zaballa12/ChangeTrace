using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ChangeTrace.Api.Integrations.AI.Cli;

public sealed class ClaudeCliRunner
{
    // sem Edit/Write o CLI nao altera arquivo nenhum
    private const string AllowedTools = "Read,Grep,Glob";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    // npm instala claude.cmd no Windows; nos demais o executavel e claude
    private static readonly string Executable = OperatingSystem.IsWindows() ? "claude.cmd" : "claude";

    // sem BOM: o marcador no inicio do stdin chegaria como caractere estranho no prompt
    private static readonly Encoding Utf8SemBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private readonly ILogger<ClaudeCliRunner> _logger;

    // sem modelo configurado, a CLI usa o padrao da conta, que costuma ser o mais caro
    private readonly string? _model;

    public ClaudeCliRunner(IConfiguration configuration, ILogger<ClaudeCliRunner> logger)
    {
        _model = configuration["ClaudeCli:Model"];
        _logger = logger;
    }

    public async Task<T> RunAsync<T>(
        string prompt, string workingDirectory, TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(workingDirectory))
        {
            throw new DirectoryNotFoundException($"Pasta do codigo nao encontrada: {workingDirectory}");
        }

        var output = await RunCliAsync(prompt, workingDirectory, timeout, cancellationToken);

        return Parse<T>(output);
    }

    private async Task<string> RunCliAsync(
        string prompt, string workingDirectory, TimeSpan timeout, CancellationToken cancellationToken)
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

        if (!string.IsNullOrWhiteSpace(_model))
        {
            startInfo.ArgumentList.Add("--model");
            startInfo.ArgumentList.Add(_model);
        }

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
        timeoutSource.CancelAfter(timeout);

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

            throw new TimeoutException($"Claude CLI excedeu {timeout.TotalSeconds:0}s e foi encerrado.");
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            // o motivo de verdade (login expirado, limite de uso) vem no "result" do stdout, nao no stderr
            var motivo = ReadResult(stdout);

            if (string.IsNullOrWhiteSpace(motivo))
            {
                motivo = $"exit code {process.ExitCode}. stderr: {Truncate(stderr)}";
            }

            throw new InvalidOperationException($"Claude CLI falhou: {motivo}");
        }

        if (!string.IsNullOrWhiteSpace(stderr))
        {
            _logger.LogWarning("Claude CLI escreveu em stderr: {Stderr}", Truncate(stderr));
        }

        return stdout;
    }

    private static string? ReadResult(string stdout)
    {
        try
        {
            using var envelope = JsonDocument.Parse(stdout);

            return envelope.RootElement.TryGetProperty("result", out var result) ? result.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// O --output-format json devolve um envelope; a resposta vem no campo "result".
    /// </summary>
    private static T Parse<T>(string stdout)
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
            return JsonSerializer.Deserialize<T>(resultText, JsonOptions)
                   ?? throw new InvalidOperationException($"Resposta vazia: {Truncate(resultText)}");
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"Resposta do Claude nao veio no formato esperado: {Truncate(resultText)}", ex);
        }
    }

    private static string Truncate(string text) =>
        text.Length <= 500 ? text : text[..500] + "...";
}
