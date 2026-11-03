namespace ChangeTrace.Api.Services;

/// <summary>Qual versao vem antes de qual, pelo nome da tag.</summary>
public static class ReleaseVersion
{
    /// <summary>
    /// Compara duas versoes parte por parte, separando por ponto: 2.26.5.1 vem antes de 2.26.9.1
    /// e 2.26.10.1 vem depois de 2.26.9.1 (comparacao numerica, nao de texto).
    /// O "v" do comeco e ignorado (v2.4.0 == 2.4.0). Parte que nao e numero e comparada como texto.
    /// Negativo: a vem antes de b.
    /// </summary>
    public static int Compare(string a, string b)
    {
        var partesA = WithoutPrefix(a).Split('.');
        var partesB = WithoutPrefix(b).Split('.');
        var tamanho = Math.Max(partesA.Length, partesB.Length);

        for (var i = 0; i < tamanho; i++)
        {
            // versao com menos partes conta como zero no que falta: 2.26 == 2.26.0
            var parteA = "0";
            var parteB = "0";

            if (i < partesA.Length)
            {
                parteA = partesA[i];
            }

            if (i < partesB.Length)
            {
                parteB = partesB[i];
            }

            int resultado;

            if (long.TryParse(parteA, out var numeroA) && long.TryParse(parteB, out var numeroB))
            {
                resultado = numeroA.CompareTo(numeroB);
            }
            else
            {
                resultado = string.Compare(parteA, parteB, StringComparison.OrdinalIgnoreCase);
            }

            if (resultado != 0)
            {
                return resultado;
            }
        }

        return 0;
    }

    private static string WithoutPrefix(string version)
    {
        if (version.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            return version.Substring(1);
        }

        return version;
    }
}
