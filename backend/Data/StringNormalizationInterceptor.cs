using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ChangeTrace.Api.Data;

/// <summary>
/// Padroniza todo texto gravado no banco, venha de onde vier (tela, IA, webhook, workers):
///   - tira os espacos do comeco e do fim;
///   - texto em branco vira null, quando a coluna aceita null.
/// Assim "vazio" no banco e sempre null, e nenhum service precisa lembrar de limpar.
/// Roda antes de cada SaveChanges, so nas entidades novas ou alteradas; consultas nao sao afetadas.
/// Listas de texto (como RepositoryModule.Paths) nao passam por aqui.
/// </summary>
public sealed class StringNormalizationInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        Normalize(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Normalize(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void Normalize(DbContext? context)
    {
        if (context == null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Added && entry.State != EntityState.Modified)
            {
                continue;
            }

            foreach (var property in entry.Properties)
            {
                if (property.Metadata.ClrType == typeof(string))
                {
                    NormalizeProperty(property);
                }
            }
        }
    }

    private static void NormalizeProperty(PropertyEntry property)
    {
        var value = property.CurrentValue as string;

        if (value == null)
        {
            return;
        }

        var trimmed = value.Trim();

        if (trimmed.Length == 0 && property.Metadata.IsNullable)
        {
            property.CurrentValue = null;
            return;
        }

        // so atribui se mudou: atribuir marca a coluna como alterada no UPDATE
        if (trimmed != value)
        {
            property.CurrentValue = trimmed;
        }
    }
}
