using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ChangeTrace.Api.Data;

// grava o texto cifrado com o Data Protection; o resto do codigo continua vendo o valor aberto.
// o EF nao chama o conversor para null: null continua null no banco
public sealed class SecretConverter : ValueConverter<string?, string>
{
    public const string Prefix = "enc:";

    public SecretConverter(IDataProtector protector, ILogger logger)
        : base(
            value => Prefix + protector.Protect(value!),
            stored => Unprotect(protector, logger, stored))
    {
    }

    private static string? Unprotect(IDataProtector protector, ILogger logger, string stored)
    {
        // valor gravado antes da criptografia: o SecretEncryptionMigrator cifra no proximo start
        if (!stored.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return stored;
        }

        try
        {
            // o valor vem do nosso banco, entao chave revogada ainda pode abrir (orientacao da Microsoft)
            var persisted = (IPersistedDataProtector)protector;
            var bytes = persisted.DangerousUnprotect(
                WebEncoders.Base64UrlDecode(stored[Prefix.Length..]),
                ignoreRevocationErrors: true,
                out _,
                out _);

            return Encoding.UTF8.GetString(bytes);
        }
        catch (CryptographicException ex)
        {
            // chave apagada da pasta: nao tem volta, o segredo precisa ser cadastrado de novo
            logger.LogWarning(ex, "Nao foi possivel abrir um segredo do repositorio; cadastre-o novamente");
            return null;
        }
    }
}
