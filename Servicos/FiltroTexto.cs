using System.Globalization;
using System.Text;

namespace ReservaSalas.Servicos;

//Normaliza texto para busca: sem acentos, minúsculo e sem espaços nas pontas
public static class FiltroTexto
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        // FormD separa a letra do acento; os NonSpacingMark são descartados.
        var decomposto = texto.Trim().Normalize(NormalizationForm.FormD);
        var construtor = new StringBuilder(decomposto.Length);

        foreach (var caractere in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                construtor.Append(char.ToLowerInvariant(caractere));
            }
        }

        return construtor.ToString().Normalize(NormalizationForm.FormC);
    }

    public static bool Contem(string? texto, string? termo)
    {
        var termoNormalizado = Normalizar(termo);

        if (termoNormalizado.Length == 0)
        {
            return true;
        }

        return Normalizar(texto).Contains(termoNormalizado, StringComparison.Ordinal);
    }
}
