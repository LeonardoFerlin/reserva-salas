using System.Net;
using System.Text.Json;

namespace ReservaSalas.Nuvem;

//Auth do Supabase; o login curto vira um e-mail sintético e o JWT é usado nas chamadas REST
public sealed class SupabaseAuth
{
    private readonly SupabaseHttp _http;

    public SupabaseAuth(SupabaseHttp http)
    {
        _http = http;
    }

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

        if (elemento.TryGetProperty("access_token", out var token)
            && token.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(token.GetString()))
        {
            _http.AccessToken = token.GetString();
        }

        return Guid.Parse(id);
    }

    // O Supabase exige e-mail; o domínio sintético evita pedir isso ao usuário.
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
