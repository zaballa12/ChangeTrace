using ChangeTrace.Api.Integrations.AI.Embeddings;
using ChangeTrace.Api.Services.History;

namespace ChangeTrace.Api.Workers;

public class HistoryEmbeddingWorker : BackgroundService
{
    private readonly TimeSpan _checkInterval;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IEmbeddingProvider _embeddingProvider;
    private readonly ILogger<HistoryEmbeddingWorker> _logger;

    public HistoryEmbeddingWorker(
        IServiceScopeFactory scopeFactory,
        IEmbeddingProvider embeddingProvider,
        IConfiguration configuration,
        ILogger<HistoryEmbeddingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _embeddingProvider = embeddingProvider;
        _checkInterval = TimeSpan.FromSeconds(configuration.GetValue("Worker:PollingSeconds", 10));
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_embeddingProvider.IsConfigured)
        {
            _logger.LogWarning("Chave da OpenAI nao configurada: vetores do historico nao serao gerados");
            return;
        }

        _logger.LogInformation("Gerador de vetores do historico iniciado");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // enquanto tiver pendente, segue lote a lote sem esperar o intervalo
                while (true)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<IHistoryEmbeddingService>();
                    var generated = await service.GenerateAsync(stoppingToken);

                    if (generated == 0)
                    {
                        break;
                    }

                    _logger.LogInformation("{Count} vetor(es) do historico gerado(s)", generated);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Falha ao gerar vetores do historico");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }
}
