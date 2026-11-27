using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.Git;
using ChangeTrace.Api.Services.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Workers;

/// <summary>
/// Varre os contextos com MappingStatus Pending, controla a situacao e manda cada um pro RepositoryMapper.
/// Mesmo formato do CommitQueueWorker: a fila e a propria coluna no banco, entao reiniciar o backend nao perde nada.
/// </summary>
public class RepositoryMappingWorker : BackgroundService
{
    private const int MaxErrorLength = 2000;

    private readonly TimeSpan _checkInterval;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RepositoryMappingWorker> _logger;

    public RepositoryMappingWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<RepositoryMappingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _checkInterval = TimeSpan.FromSeconds(configuration.GetValue("Worker:PollingSeconds", 10));
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Mapeador de repositorios iniciado");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // enquanto tiver repositorio na fila, processa sem esperar o intervalo.
                // mapeamento e revisao no mesmo laco: os dois usam o worktree context, um de cada vez
                while (await ProcessNextAsync(stoppingToken) || await ProcessNextReviewAsync(stoppingToken))
                {
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha no laco do mapeador de repositorios");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }

    private async Task<bool> ProcessNextAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var gitWorkspace = scope.ServiceProvider.GetRequiredService<IGitWorkspace>();
        var mapper = scope.ServiceProvider.GetRequiredService<IRepositoryMapper>();

        var context = await db.RepositoryContexts
            .Include(x => x.Repository!).ThenInclude(x => x.Settings)
            .Where(x => x.MappingStatus == MappingStatus.Pending)
            .OrderBy(x => x.UpdatedAt)
            .FirstOrDefaultAsync(stoppingToken);

        if (context == null)
        {
            return false;
        }

        context.MappingStatus = MappingStatus.Running;
        context.MappingError = null;
        await db.SaveChangesAsync(stoppingToken);

        try
        {
            var repository = context.Repository!;

            if (repository.Settings == null)
            {
                throw new InvalidOperationException($"Repositorio {repository.FullName} sem RepositorySettings.");
            }

            var codePath = await gitWorkspace.CheckoutAsync(
                repository, repository.Settings.Branch, GitWorkspace.ContextWorktree, stoppingToken);
            await mapper.MapAsync(repository, codePath, stoppingToken);

            context.MappingStatus = MappingStatus.Done;
            await db.SaveChangesAsync(stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Erro ao mapear o repositorio {Id}", context.RepositoryId);

            // grava direto no banco: se a falha foi no meio da gravacao do mapeamento,
            // o que ficou pela metade no EF nao vai junto
            var mensagem = ex.Message;

            if (mensagem.Length > MaxErrorLength)
            {
                mensagem = mensagem.Substring(0, MaxErrorLength);
            }

            await db.RepositoryContexts
                .Where(x => x.Id == context.Id)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(c => c.MappingStatus, MappingStatus.Failed)
                    .SetProperty(c => c.MappingError, mensagem), stoppingToken);
        }

        return true;
    }

    private async Task<bool> ProcessNextReviewAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var gitWorkspace = scope.ServiceProvider.GetRequiredService<IGitWorkspace>();
        var reviewer = scope.ServiceProvider.GetRequiredService<IContextReviewer>();

        var context = await db.RepositoryContexts
            .Include(x => x.Repository!).ThenInclude(x => x.Settings)
            .Where(x => x.ReviewStatus == MappingStatus.Pending)
            .OrderBy(x => x.UpdatedAt)
            .FirstOrDefaultAsync(stoppingToken);

        if (context == null)
        {
            return false;
        }

        context.ReviewStatus = MappingStatus.Running;
        context.ReviewError = null;
        await db.SaveChangesAsync(stoppingToken);

        try
        {
            var repository = context.Repository!;

            if (repository.Settings == null)
            {
                throw new InvalidOperationException($"Repositorio {repository.FullName} sem RepositorySettings.");
            }

            var codePath = await gitWorkspace.CheckoutAsync(
                repository, repository.Settings.Branch, GitWorkspace.ContextWorktree, stoppingToken);
            await reviewer.ReviewAsync(repository, codePath, stoppingToken);

            context.ReviewStatus = MappingStatus.Done;
            await db.SaveChangesAsync(stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Erro ao revisar o contexto do repositorio {Id}", context.RepositoryId);

            var mensagem = ex.Message;

            if (mensagem.Length > MaxErrorLength)
            {
                mensagem = mensagem.Substring(0, MaxErrorLength);
            }

            await db.RepositoryContexts
                .Where(x => x.Id == context.Id)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(c => c.ReviewStatus, MappingStatus.Failed)
                    .SetProperty(c => c.ReviewError, mensagem), stoppingToken);
        }

        return true;
    }
}
