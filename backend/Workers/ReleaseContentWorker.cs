using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Services.Releases;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Workers;

public class ReleaseContentWorker : BackgroundService
{
    private const int MaxErrorLength = 2000;

    private readonly TimeSpan _checkInterval;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReleaseContentWorker> _logger;

    public ReleaseContentWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<ReleaseContentWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _checkInterval = TimeSpan.FromSeconds(configuration.GetValue("Worker:PollingSeconds", 10));
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Gerador de conteudo de versao iniciado");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // enquanto tiver conteudo na fila, processa sem esperar o intervalo
                while (await ProcessNextAsync(stoppingToken))
                {
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha no laço do gerador de conteudo de versao");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }

    private async Task<bool> ProcessNextAsync(CancellationToken stoppingToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var releaseContentService = scope.ServiceProvider.GetRequiredService<IReleaseContentService>();

        var release = await db.Releases
            .Where(x => x.ContentStatus == ReleaseContentStatus.Pending)
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync(stoppingToken);

        if (release == null)
        {
            return false;
        }

        release.ContentStatus = ReleaseContentStatus.Processing;
        await db.SaveChangesAsync(stoppingToken);

        try
        {
            await releaseContentService.GenerateAsync(release.Id, stoppingToken);

            release.ContentStatus = ReleaseContentStatus.Done;
            release.ContentGeneratedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Erro ao gerar o conteudo da release {ReleaseId}", release.Id);

            var mensagem = ex.Message;

            if (mensagem.Length > MaxErrorLength)
            {
                mensagem = mensagem.Substring(0, MaxErrorLength);
            }

            await db.Releases
                .Where(x => x.Id == release.Id)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(r => r.ContentStatus, ReleaseContentStatus.Failed)
                    .SetProperty(r => r.ContentError, mensagem), stoppingToken);
        }

        return true;
    }
}
