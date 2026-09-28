using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Services;

public interface ISettingsService
{
    Task<Settings> GetAsync(CancellationToken cancellationToken);
}

public sealed class SettingsService : ISettingsService
{
    private readonly AppDbContext _db;

    public SettingsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Settings> GetAsync(CancellationToken cancellationToken)
    {
        // Recupera as configurações do banco de dados
        return await _db.Settings
            .AsNoTracking() // Não rastrear alterações para melhorar o desempenho
            .FirstAsync(cancellationToken); // Retorna a primeira configuração encontrada (assumindo que há apenas uma)
    }
}
