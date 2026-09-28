using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Services;

/// <summary>
/// Tira commits Pending da fila e processa um por vez, em segundo plano.
/// </summary>
public class CommitProcessorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CommitProcessorService> _logger;

    public CommitProcessorService(IServiceScopeFactory scopeFactory, ILogger<CommitProcessorService> logger)
    {
        _scopeFactory = scopeFactory;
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
                while (await ProcessarProximoAsync(stoppingToken))
                {
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha no laco do processador de commits");
            }

            await Task.Delay(await ObterIntervaloAsync(stoppingToken), stoppingToken);
        }
    }

    private async Task<TimeSpan> ObterIntervaloAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var settings = await scope.ServiceProvider.GetRequiredService<ISettingsService>()
            .GetAsync(stoppingToken);

        return TimeSpan.FromSeconds(settings.QueuePollingSeconds);
    }

    /// <returns>true se processou algum commit, false se a fila estava vazia.</returns>
    private async Task<bool> ProcessarProximoAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var processor = scope.ServiceProvider.GetRequiredService<ICommitProcessor>();

        var commit = await db.Commits
            .Where(x => x.Status == CommitStatus.Pending)
            .OrderBy(x => x.CreatedAt)
            .FirstOrDefaultAsync(stoppingToken);

        if (commit is null)
            return false;

        commit.Status = CommitStatus.Processing;
        commit.StartedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(stoppingToken);

        try
        {
            await processor.ProcessarAsync(commit, stoppingToken);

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
