using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using ChangeTrace.Api.Domain.Entities;

namespace ChangeTrace.Api.Integrations.Git;

public interface IGitWorkspace
{
    Task<string> CheckoutAsync(
        Repository repository, string revision, string worktree, CancellationToken cancellationToken);
}

/// <summary>
/// Copia do codigo que a IA le durante a analise. O ChangeTrace mantem o proprio clone
/// de cada repositorio, feito com o token do GitHub, em %LOCALAPPDATA%\ChangeTrace\repos\{id}:
///   repo.git  clone bare, so o historico; recebe o fetch a cada uso
///   code      worktree da analise de commit, no commit analisado
///   context   worktree do mapeamento e da revisao do contexto, na ponta da branch
/// Cada worktree e reaproveitado entre usos e tem um worker so: o CommitQueueWorker usa o code,
/// um commit por vez, e o RepositoryMappingWorker usa o context. Assim um nunca troca os
/// arquivos que o outro esta lendo.
/// </summary>
public sealed class GitWorkspace : IGitWorkspace
{
    public const string CommitWorktree = "code";

    public const string ContextWorktree = "context";

    // os dois workers podem chegar juntos no mesmo clone: fetch e worktree add ao mesmo tempo
    // brigam pelos locks do git. So os comandos git esperam; a leitura da IA roda em paralelo
    private static readonly ConcurrentDictionary<int, SemaphoreSlim> RepositoryLocks = new();

    private static readonly string RepositoriesRoot = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ChangeTrace", "repos");

    // clone e fetch de repositorio grande podem demorar
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(10);

    private readonly ILogger<GitWorkspace> _logger;

    public GitWorkspace(ILogger<GitWorkspace> logger)
    {
        _logger = logger;
    }

    public async Task<string> CheckoutAsync(
        Repository repository, string revision, string worktree, CancellationToken cancellationToken)
    {
        var token = repository.Settings?.GitHubToken;

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                $"Token do GitHub nao configurado para {repository.FullName}; o provider CLI precisa dele para clonar o repositorio.");
        }

        var repositoryLock = RepositoryLocks.GetOrAdd(repository.Id, _ => new SemaphoreSlim(1, 1));
        await repositoryLock.WaitAsync(cancellationToken);

        try
        {
            return await CheckoutLockedAsync(repository, revision, worktree, token, cancellationToken);
        }
        finally
        {
            repositoryLock.Release();
        }
    }

    private async Task<string> CheckoutLockedAsync(
        Repository repository, string revision, string worktree, string token, CancellationToken cancellationToken)
    {
        var root = Path.Combine(RepositoriesRoot, repository.Id.ToString());
        var gitPath = Path.Combine(root, "repo.git");
        var codePath = Path.Combine(root, worktree);
        var url = $"https://github.com/{repository.FullName}.git";

        if (Directory.Exists(gitPath))
        {
            // owner/nome pode ter mudado no cadastro
            await RunGitAsync(gitPath, null, cancellationToken, "remote", "set-url", "origin", url);

            // clone bare nao tem refspec de fetch configurado: sem ele so viria o HEAD
            await RunGitAsync(gitPath, token, cancellationToken,
                "fetch", "origin", "--prune", "+refs/heads/*:refs/heads/*");
        }
        else
        {
            _logger.LogInformation("Clonando {Repository} em {Path}", repository.FullName, gitPath);

            Directory.CreateDirectory(root);

            // bare: sem pasta de trabalho. blob:none: o conteudo dos arquivos so e baixado
            // no checkout, e so o que o commit analisado precisa
            await RunGitAsync(root, token, cancellationToken,
                "clone", "--bare", "--filter=blob:none", url, gitPath);
        }

        // o checkout baixa sob demanda os arquivos que faltam, por isso tambem leva o token.
        // no worktree o .git e um arquivo apontando pro clone, nao uma pasta
        if (Path.Exists(Path.Combine(codePath, ".git")))
        {
            await RunGitAsync(codePath, token, cancellationToken, "checkout", "--detach", "--force", revision);
        }
        else
        {
            // pasta sobrando sem .git faria o worktree add recusar o caminho
            if (Directory.Exists(codePath))
                Directory.Delete(codePath, recursive: true);

            // limpa o registro de worktree cuja pasta foi apagada
            await RunGitAsync(gitPath, null, cancellationToken, "worktree", "prune");

            await RunGitAsync(gitPath, token, cancellationToken,
                "worktree", "add", "--detach", "--force", codePath, revision);
        }

        _logger.LogInformation("Codigo de {Repository} em {Revision}: {Path}",
            repository.FullName, revision, codePath);

        return codePath;
    }

    private async Task RunGitAsync(
        string workingDirectory, string? gitHubToken, CancellationToken cancellationToken, params string[] args)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "git",
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var arg in args)
            startInfo.ArgumentList.Add(arg);

        // sem terminal pra responder: pedido de credencial tem que falhar, nao travar o worker
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
        startInfo.Environment["GCM_INTERACTIVE"] = "never";

        if (!string.IsNullOrWhiteSpace(gitHubToken))
        {
            // config so desta execucao, via ambiente: o token nao aparece na linha de comando
            // nem fica gravado no clone. O escopo pela URL evita mandar o header pra outro host
            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"x-access-token:{gitHubToken}"));
            startInfo.Environment["GIT_CONFIG_COUNT"] = "1";
            startInfo.Environment["GIT_CONFIG_KEY_0"] = "http.https://github.com/.extraHeader";
            startInfo.Environment["GIT_CONFIG_VALUE_0"] = $"Authorization: Basic {credentials}";
        }

        using var process = new Process { StartInfo = startInfo };

        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Nao foi possivel executar 'git'. O Git esta instalado e no PATH?", ex);
        }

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
                _logger.LogWarning(ex, "Falha ao encerrar o processo do git");
            }

            if (cancellationToken.IsCancellationRequested)
                throw;

            throw new TimeoutException($"git {string.Join(' ', args)} excedeu {Timeout.TotalSeconds:0}s e foi encerrado.");
        }

        await stdoutTask;
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"git {string.Join(' ', args)} falhou (exit code {process.ExitCode}): {stderr.Trim()}");
        }
    }
}
