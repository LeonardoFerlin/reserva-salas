using System.Text;
using ReservaSalas.Persistencia;

namespace ReservaSalas.Nuvem;

/// <summary>
/// Configuração do Supabase. Lê variáveis de ambiente e, como conveniência
/// local, um arquivo .env na raiz do projeto (que está no .gitignore).
/// A chave anônima é pública por natureza; a service_role NUNCA é aceita aqui.
/// </summary>
public sealed class SupabaseOpcoes
{
    public required string Url { get; init; }

    public required string AnonKey { get; init; }

    public int TimeoutSegundos { get; init; } = 10;

    public int Tentativas { get; init; } = 3;

    public static SupabaseOpcoes Carregar()
    {        var arquivo = LerArquivoEnv();

        var url = Obter("SUPABASE_URL") ?? arquivo.GetValueOrDefault("SUPABASE_URL");
        var anonKey = Obter("SUPABASE_ANON_KEY") ?? arquivo.GetValueOrDefault("SUPABASE_ANON_KEY");

        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(anonKey))
        {
            throw new InvalidOperationException(
                "Modo nuvem sem configuração. Defina SUPABASE_URL e SUPABASE_ANON_KEY " +
                "(variáveis de ambiente ou .env na raiz do projeto).");
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException("SUPABASE_URL inválida.");
        }

        if (PareceServiceRole(anonKey))
        {
            throw new InvalidOperationException(
                "A chave informada é service_role. Ela ignora o RLS e não pode ser usada no cliente. " +
                "Use a chave anon/public.");
        }

        var timeout = LerInteiro("SUPABASE_TIMEOUT", 10, 3, 120);
        var tentativas = LerInteiro("SUPABASE_TENTATIVAS", 3, 1, 5);

        return new SupabaseOpcoes
        {
            Url = url.TrimEnd('/'),
            AnonKey = anonKey.Trim(),
            TimeoutSegundos = timeout,
            Tentativas = tentativas
        };
    }

    /// <summary>Modo escolhido por --nuvem, RESERVA_MODO ou .env.</summary>
    public static string Modo()
    {
        var valor = Obter("RESERVA_MODO") ?? LerArquivoEnv().GetValueOrDefault("RESERVA_MODO");

        return string.Equals(valor, "nuvem", StringComparison.OrdinalIgnoreCase)
            ? "nuvem"
            : "local";
    }

    private static string? Obter(string nome)
    {
        var valor = Environment.GetEnvironmentVariable(nome);
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    private static int LerInteiro(string nome, int padrao, int minimo, int maximo)
    {
        var texto = Obter(nome);

        if (texto is null)
        {
            return padrao;
        }

        return int.TryParse(texto, out var valor) && valor >= minimo && valor <= maximo
            ? valor
            : padrao;
    }

    private static Dictionary<string, string> LerArquivoEnv()
    {
        var valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!File.Exists(Caminhos.ArquivoEnv))
        {
            return valores;
        }

        foreach (var linha in File.ReadAllLines(Caminhos.ArquivoEnv))
        {
            var texto = linha.Trim();

            if (texto.Length == 0 || texto.StartsWith('#'))
            {
                continue;
            }

            if (texto.StartsWith("export ", StringComparison.OrdinalIgnoreCase))
            {
                texto = texto["export ".Length..].Trim();
            }

            var separador = texto.IndexOf('=');

            if (separador <= 0)
            {
                continue;
            }

            var chave = texto[..separador].Trim();
            var valor = texto[(separador + 1)..].Trim().Trim('"', '\'');

            valores[chave] = valor;
        }

        return valores;
    }

    /// <summary>
    /// Detecta o claim role=service_role em um JWT, evitando que a chave
    /// administrativa seja usada no aplicativo cliente.
    /// </summary>
    private static bool PareceServiceRole(string chave)
    {
        var partes = chave.Split('.');

        if (partes.Length != 3)
        {
            return false;
        }

        try
        {
            var payload = partes[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

            var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));

            return json.Contains("\"service_role\"", StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
