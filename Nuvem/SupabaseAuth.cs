using System.Net;
using System.Text.Json;

namespace ReservaSalas.Nuvem;

/// <summary>
/// Autenticação no Supabase Auth. O login curto do sistema vira um e-mail
/// sintético (ana -> ana@reserva.local); o JWT resultante é usado nas chamadas
/// REST e é o que permite ao RLS identificar o usuário (auth.uid()).
/// </summary>
public sealed class SupabaseAuth
{
    private readonly SupabaseHttp _http;

    public SupabaseAuth(SupabaseHttp http)
    {
        _http = http;
    }

    /// <summary>Autentica e deixa o AccessToken pronto para as próximas chamadas.</summary>
    public Guid Entrar(string login, string senha)
    {
        ValidarCredenciais(login, senha);

        var elemento = _http.Enviar(
            HttpMethod.Post,
            "auth/v1/token?grant_type=password",
            new { email = EmailDe(login), password = senha },
            usarToken: false);

        var token = LerTexto(elemento, "access_token")
            ?? throw new SupabaseException("Resposta de login sem access_token.");

        if (!elemento.TryGetProperty("user", out var usuario))
        {
            throw new SupabaseException("Resposta de login sem usuário.");
        }

        var id = LerTexto(usuario, "id")
            ?? throw new SupabaseException("Resposta de login sem id do usuário.");

        SupabaseHttp.ValidarUuid(id, "id do usuário");

        _http.AccessToken = token;

        return Guid.Parse(id);
    }

    /// <summary>Cria o usuário no Supabase Auth e devolve o uuid (auth.users.id).</summary>
    public Guid Cadastrar(string login, string senha)
    {
        ValidarCredenciais(login, senha);

        var elemento = _http.Enviar(
            HttpMethod.Post,
            "auth/v1/signup",
            new { email = EmailDe(login), password = senha },
            usarToken: false);

        var usuario = elemento.TryGetProperty("user", out var encontrado) ? encontrado : elemento;
        var id = LerTexto(usuario, "id")
            ?? throw new SupabaseException("Resposta de cadastro sem id do usuário.");

        SupabaseHttp.ValidarUuid(id, "id do usuário");

        // Se o projeto permitir login imediato, aproveita a sessão devolvida.
        if (elemento.TryGetProperty("access_token", out var token)
            && token.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(token.GetString()))
        {
            _http.AccessToken = token.GetString();
        }

        return Guid.Parse(id);
    }

    public static string EmailDe(string login) =>
        $"{login.Trim().ToLowerInvariant()}@reserva.local";

    private static void ValidarCredenciais(string login, string senha)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(senha))
        {
            throw new SupabaseException("Informe login e senha.", HttpStatusCode.BadRequest);
        }
    }

    private static string? LerTexto(JsonElement elemento, string propriedade)
    {
        return elemento.TryGetProperty(propriedade, out var valor)
            && valor.ValueKind == JsonValueKind.String
            ? valor.GetString()
            : null;
    }
}
