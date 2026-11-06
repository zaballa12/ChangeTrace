using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Data;

// cifra os segredos que ficaram em texto puro de antes da criptografia; roda no start
public static class SecretEncryptionMigrator
{
    public static void EncryptPlainSecrets(AppDbContext db, ILogger logger)
    {
        // a consulta vai crua: pelo EF o conversor esconderia o prefixo
        var ids = db.Database
            .SqlQueryRaw<int>(
                """
                SELECT id AS "Value" FROM repository_settings
                WHERE (github_token IS NOT NULL AND github_token NOT LIKE 'enc:%')
                   OR (github_webhook_secret IS NOT NULL AND github_webhook_secret NOT LIKE 'enc:%')
                """)
            .ToList();

        if (ids.Count == 0)
        {
            return;
        }

        var settings = db.RepositorySettings.Where(x => ids.Contains(x.Id)).ToList();

        foreach (var item in settings)
        {
            // o valor lido ja veio aberto; marcar como alterado faz o UPDATE gravar cifrado
            var entry = db.Entry(item);
            entry.Property(x => x.GitHubToken).IsModified = item.GitHubToken != null;
            entry.Property(x => x.GitHubWebhookSecret).IsModified = item.GitHubWebhookSecret != null;
        }

        db.SaveChanges();

        logger.LogInformation("Segredos cifrados em {Count} configuracao(oes) de repositorio", settings.Count);
    }
}
