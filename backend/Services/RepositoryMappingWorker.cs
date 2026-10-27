using AgenteDocumentacao.Data;
using AgenteDocumentacao.Integrations.Git;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Services;

/// <summary>
/// Consome a RepositoryMappingQueue: posiciona o codigo na branch monitorada e roda o mapeamento.
/// Um repositorio por vez; o mapeamento leva minutos e nao pode depender da tela aberta.
/// </summary>
public class RepositoryMappingWorker : BackgroundService
{
    private readonly RepositoryMappingQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RepositoryMappingWorker> _logger;

    public RepositoryMappingWorker(
        RepositoryMappingQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<RepositoryMappingWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var repositoryId in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await MapAsync(repositoryId, stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // o contexto fica vazio: a tela mostra "ainda nao mapeado" e o botao pra tentar de novo
                _logger.LogError(ex, "Erro ao mapear o repositorio {Id}", repositoryId);
            }
        }
    }

    private async Task MapAsync(int repositoryId, CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var gitWorkspace = scope.ServiceProvider.GetRequiredService<IGitWorkspace>();
        var mapper = scope.ServiceProvider.GetRequiredService<IRepositoryMapper>();

        var repository = await db.Repositories
            .Include(x => x.Settings)
            .Include(x => x.Context!).ThenInclude(x => x.Modules)
            .FirstOrDefaultAsync(x => x.Id == repositoryId, stoppingToken);

        // excluido depois de entrar na fila
        if (repository?.Settings is null)
            return;

        var codePath = await gitWorkspace.CheckoutAsync(repository, repository.Settings.Branch, stoppingToken);
        await mapper.MapAsync(repository, codePath, stoppingToken);

        await db.SaveChangesAsync(stoppingToken);
    }
}
