using System.Globalization;
using System.Text;

namespace ReservaSalas.Servicos;

/// <summary>
/// Normalização de texto para busca: remove acentos, converte para minúsculas
/// e ignora espaços nas pontas. Função pura, sem banco e sem console.
/// </summary>
public static class FiltroTexto
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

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
