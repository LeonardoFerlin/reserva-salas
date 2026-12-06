using System.Globalization;

namespace ReservaSalas.Interface;

//Leitura de dados do console: prompts, validação e senha sem eco
public static class EntradaConsole
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    private static readonly string[] FormatosData =
    {
        "dd/MM/yyyy HH:mm",
        "dd/MM/yyyy",
        "yyyy-MM-dd HH:mm"
    };

    public static string LerTexto(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(texto))
        {
            throw new ArgumentException("Este campo é obrigatório.");
        }

        return texto.Trim();
    }

    public static string LerTextoComPadrao(string rotulo, string padrao)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        return string.IsNullOrWhiteSpace(texto) ? padrao : texto.Trim();
    }

    public static string? LerTextoOpcional(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        return string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    }

    public static bool Confirmar(string rotulo, bool padrao = false)
    {
        var sufixo = padrao ? "[S/n]" : "[s/N]";
        Console.Write($"{rotulo} {sufixo}: ");
        var resposta = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(resposta))
        {
            return padrao;
        }

        return resposta.Trim().StartsWith("s", StringComparison.OrdinalIgnoreCase);
    }

    public static long LerLong(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (!long.TryParse(texto, out var valor))
        {
            throw new ArgumentException("Número inválido.");
        }

        return valor;
    }

    public static int LerInteiro(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (!int.TryParse(texto, out var valor))
        {
            throw new ArgumentException("Número inválido.");
        }

        return valor;
    }

    public static long? LerLongOpcional(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        if (!long.TryParse(texto, out var valor))
        {
            throw new ArgumentException("Número inválido.");
        }

        return valor;
    }

    public static int? LerInteiroOpcional(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        if (!int.TryParse(texto, out var valor))
        {
            throw new ArgumentException("Número inválido.");
        }

        return valor;
    }

    public static decimal? LerDecimalOpcional(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        if (decimal.TryParse(texto, NumberStyles.Number, Cultura, out var valor)
            || decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out valor))
        {
            return valor;
        }

        throw new ArgumentException("Valor inválido.");
    }

    public static DateTime LerDataHora(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (!DateTime.TryParseExact(texto, FormatosData, Cultura, DateTimeStyles.None, out var data))
        {
            throw new ArgumentException(
                "Data/hora inválida. Use dd/MM/aaaa HH:mm (ex.: 20/12/2026 14:00).");
        }

        return data;
    }

    public static DateTime? LerDataHoraOpcional(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        if (!DateTime.TryParseExact(texto, FormatosData, Cultura, DateTimeStyles.None, out var data))
        {
            throw new ArgumentException(
                "Data/hora inválida. Use dd/MM/aaaa HH:mm (ex.: 20/12/2026 14:00).");
        }

        return data;
    }

    public static DateTime? LerDataHoraOuManter(string rotulo, DateTime? atual)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(texto))
        {
            return atual;
        }

        if (texto.Trim() == "0")
        {
            return null;
        }

        if (!DateTime.TryParseExact(texto, FormatosData, Cultura, DateTimeStyles.None, out var data))
        {
            throw new ArgumentException(
                "Data/hora inválida. Use dd/MM/aaaa HH:mm (ex.: 20/12/2026 14:00).");
        }

        return data;
    }

    public static string LerSenha(string rotulo = "Senha: ")
    {
        Console.Write(rotulo);

        // Em pipe/teste não há teclado interativo; lê a linha normalmente.
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? string.Empty;
        }

        var senha = string.Empty;

        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);

            if (tecla.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return senha;
            }

            if (tecla.Key == ConsoleKey.Backspace)
            {
                if (senha.Length > 0)
                {
                    senha = senha[..^1];
                    Console.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(tecla.KeyChar))
            {
                senha += tecla.KeyChar;
                Console.Write('*');
            }
        }
    }

    public static void Pausar()
    {
        // Em execução não interativa, não bloqueia esperando Enter.
        if (Console.IsInputRedirected)
        {
            return;
        }

        Console.WriteLine();
        Console.Write("Pressione Enter para continuar...");
        Console.ReadLine();
    }
}
