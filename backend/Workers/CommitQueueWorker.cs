using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Services.Commits;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Workers;

/// <summary>
/// Varre a fila de commits Pending, controla o status e manda cada um pro CommitAnalyzer.
/// </summary>
public class CommitQueueWorker : BackgroundService
{
    private readonly TimeSpan _pollingInterval;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CommitQueueWorker> _logger;

    public CommitQueueWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<CommitQueueWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _pollingInterval = TimeSpan.FromSeconds(configuration.GetValue("Worker:PollingSeconds", 10));
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Processador de commits iniciado");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // enquanto tiver commit na fila, processa sem esperar o intervalo
                while (await ProcessNextAsync(stoppingToken))
                {
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha no laco do processador de commits");
            }

            await Task.Delay(_pollingInterval, stoppingToken);
        }
    }

    /// <returns>true se processou algum commit, false se a fila estava vazia.</returns>
    private async Task<bool> ProcessNextAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var analyzer = scope.ServiceProvider.GetRequiredService<ICommitAnalyzer>();

        // commit de repositorio ainda nao mapeado (contexto vazio) espera na fila
        var commit = await db.Commits
            .Include(x => x.Repository!).ThenInclude(x => x.Settings)
            .Include(x => x.Repository!).ThenInclude(x => x.Context!).ThenInclude(x => x.Modules)
            .Where(x => x.Status == CommitStatus.Pending &&
                        (x.Repository!.Context!.Summary != null || x.Repository.Context.Modules.Any()))
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(stoppingToken);

        if (commit == null)
            return false;

        commit.Status = CommitStatus.Processing;
        commit.StartedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(stoppingToken);

        try
        {
            await analyzer.AnalyzeAsync(commit, stoppingToken);

            commit.Status = CommitStatus.Analyzed;
            commit.ErrorMessage = null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar o commit {Sha}", commit.CommitSha);

            commit.Status = CommitStatus.Failed;
            commit.ErrorMessage = ex.Message;
        }

        commit.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(stoppingToken);

        return true;
    }
}
