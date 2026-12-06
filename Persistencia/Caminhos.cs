namespace ReservaSalas.Persistencia;

//Caminhos do projeto e dos dados locais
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

    // Sobe a partir do executável até achar o .csproj; funciona com "dotnet run" e com o .exe em bin/.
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
