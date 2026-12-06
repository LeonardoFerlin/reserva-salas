namespace ReservaSalas.Persistencia;

/// <summary>
/// Centraliza os caminhos usados pela aplicação.
/// A raiz do projeto é descoberta subindo a partir da pasta do executável
/// até encontrar o arquivo .csproj, para que o programa funcione tanto com
/// "dotnet run" quanto chamando o .exe dentro de bin/.
/// </summary>
public static class Caminhos
{
    public static string RaizProjeto { get; } = LocalizarRaizProjeto();

    public static string PastaBanco => Path.GetFullPath(Path.Combine(RaizProjeto, "Banco"));

    public static string ArquivoBanco => Path.GetFullPath(Path.Combine(PastaBanco, "reservas.db"));

    public static string ArquivoScript => Path.GetFullPath(Path.Combine(PastaBanco, "script.sql"));

    public static string PastaMigracoes => Path.GetFullPath(Path.Combine(PastaBanco, "migracoes"));

    public static string PastaDados =>
        Path.GetFullPath(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ReservaSalas"));

    public static string ArquivoPreferencias => Path.GetFullPath(Path.Combine(PastaDados, "preferencias.json"));

    public static string ArquivoEnv => Path.GetFullPath(Path.Combine(RaizProjeto, ".env"));

    private static string LocalizarRaizProjeto()
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);

        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "ReservaSalas.csproj")))
        {
            pasta = pasta.Parent;
        }

        return pasta?.FullName ?? AppContext.BaseDirectory;
    }
}
