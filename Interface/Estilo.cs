namespace ReservaSalas.Interface;

//Cores e separadores do console; cores só são aplicadas em terminal interativo
public static class Estilo
{
    public const int LarguraPadrao = 64;

    public static void Titulo(string texto)
    {
        Console.WriteLine();
        ComCor(ConsoleColor.Cyan, () => Console.WriteLine($"=== {texto} ==="));
    }

    public static void Secao(string texto)
    {
        Console.WriteLine();
        ComCor(ConsoleColor.DarkCyan, () => Console.WriteLine($"--- {texto} ---"));
    }

    public static void Sucesso(string texto) => ComCor(ConsoleColor.Green, () => Console.WriteLine(texto));

    public static void Aviso(string texto) => ComCor(ConsoleColor.Yellow, () => Console.WriteLine(texto));

    public static void Erro(string texto) => ComCor(ConsoleColor.Red, () => Console.WriteLine(texto));

    public static void Separador(int largura = LarguraPadrao)
    {
        Console.WriteLine(new string('-', Math.Max(10, largura)));
    }

    public static void Carregando(string texto = "Carregando...")
    {
        if (!Console.IsOutputRedirected)
        {
            Console.WriteLine(texto);
        }
    }

    private static void ComCor(ConsoleColor cor, Action acao)
    {
        if (Console.IsOutputRedirected)
        {
            acao();
            return;
        }

        var anterior = Console.ForegroundColor;
        Console.ForegroundColor = cor;
        acao();
        Console.ForegroundColor = anterior;
    }
}
