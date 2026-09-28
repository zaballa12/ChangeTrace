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

    /// <summary>A tabela tem sempre uma linha so, criada pela migration.</summary>
    public async Task<Settings> GetAsync(CancellationToken cancellationToken)
    {
        return await _db.Settings.AsNoTracking().FirstAsync(cancellationToken);
    }
}
