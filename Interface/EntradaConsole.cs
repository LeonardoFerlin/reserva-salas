using System.Globalization;

namespace ReservaSalas.Interface;

/// <summary>
/// Centraliza a leitura de dados do console: prompts, TryParse, senha sem eco
/// e pausa entre telas. Menu e MenuUsuarios compartilham o mesmo comportamento.
/// </summary>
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

    /// <summary>
    /// Lê um texto aceitando vazio: se o usuário só pressionar Enter,
    /// devolve o valor padrão (usado na edição, para manter o valor atual).
    /// </summary>
    public static string LerTextoComPadrao(string rotulo, string padrao)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        return string.IsNullOrWhiteSpace(texto) ? padrao : texto.Trim();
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

    public static string LerSenha(string rotulo = "Senha: ")
    {
        Console.Write(rotulo);

        // Quando a entrada vem de um arquivo/pipe (testes automatizados),
        // não há console interativo para ler tecla por tecla.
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
        // Em execução não interativa (pipe), não bloqueia esperando Enter.
        if (Console.IsInputRedirected)
        {
            return;
        }

        Console.WriteLine();
        Console.Write("Pressione Enter para continuar...");
        Console.ReadLine();
    }
}
