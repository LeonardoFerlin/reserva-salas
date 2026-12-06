using System.Net;
using ReservaSalas.Dominio;
using ReservaSalas.Persistencia;

namespace ReservaSalas.Nuvem;

//Perfis no Supabase; login curto no domínio e auth_id como vínculo com auth.users
public sealed class SupabaseUsuarioRepositorio : IUsuarioRepositorio
{
    private readonly SupabaseHttp _http;
    private readonly SupabaseAuth _auth;

    public SupabaseUsuarioRepositorio(SupabaseHttp http, SupabaseAuth auth)
    {
        _http = http;
        _auth = auth;
    }

    public Usuario? BuscarPorLogin(string login)
    {
        var elemento = _http.Enviar(
            HttpMethod.Get,
            $"rest/v1/profiles?select=*&login=eq.{SupabaseHttp.Codificar(login)}&ativo=eq.true");

        return Mapear(_http.ObterUm(elemento));
    }

    public Usuario? BuscarPorId(long usuarioId)
    {
        var elemento = _http.Enviar(
            HttpMethod.Get,
            $"rest/v1/profiles?select=*&id=eq.{usuarioId}&ativo=eq.true");

        return Mapear(_http.ObterUm(elemento));
    }

    public List<Usuario> ListarTodos()
    {
        var elemento = _http.Enviar(
            HttpMethod.Get,
            "rest/v1/profiles?select=*&ativo=eq.true&order=nome.asc");

        return SupabaseHttp.DesserializarLista<ProfileDto>(elemento)
            .Select(Mapear)
            .ToList();
    }

    public bool LoginExiste(string login)
    {
        var elemento = _http.Enviar(
            HttpMethod.Get,
            $"rest/v1/profiles?select=id&login=eq.{SupabaseHttp.Codificar(login)}");

        return elemento.ValueKind == System.Text.Json.JsonValueKind.Array
            && elemento.GetArrayLength() > 0;
    }

    public long Inserir(string login, string nome, string senha, string senhaHash)
    {
        // O cadastro no Auth pode trocar o token; restaura o do admin antes de gravar o profile.
        var tokenAnterior = _http.AccessToken;
        Guid authId;

        try
        {
            authId = _auth.Cadastrar(login, senha);
        }
        finally
        {
            _http.AccessToken = tokenAnterior;
        }

        var elemento = _http.Enviar(
            HttpMethod.Post,
            "rest/v1/profiles?select=*",
            new
            {
                auth_id = authId,
                login = login.Trim().ToLowerInvariant(),
                nome,
                perfil = "USUARIO",
                ativo = true
            },
            prefer: "return=representation");

        var dto = SupabaseHttp.DesserializarLista<ProfileDto>(elemento).FirstOrDefault()
            ?? throw new SupabaseException("O Supabase não devolveu o perfil criado.");

        return dto.Id;
    }

    public bool Atualizar(long usuarioId, string nome, string? senha, string? senhaHash)
    {
        // Alterar senha de outro usuário exige o fluxo do Auth, não um PATCH em profiles.
        if (!string.IsNullOrWhiteSpace(senha))
        {
            throw new SupabaseException(
                "No modo nuvem, a senha de outro usuário deve ser alterada pelo fluxo de " +
                "recuperação do Supabase Auth (ou por uma Edge Function com service_role).");
        }

        var elemento = _http.Enviar(
            HttpMethod.Patch,
            $"rest/v1/profiles?id=eq.{usuarioId}&select=*",
            new { nome },
            prefer: "return=representation");

        return elemento.ValueKind == System.Text.Json.JsonValueKind.Array
            && elemento.GetArrayLength() > 0;
    }

    // Remoção lógica; reservas e histórico continuam intactos.
    public bool Remover(long usuarioId)
    {
        var elemento = _http.Enviar(
            HttpMethod.Patch,
            $"rest/v1/profiles?id=eq.{usuarioId}&select=*",
            new { ativo = false },
            prefer: "return=representation");

        return elemento.ValueKind == System.Text.Json.JsonValueKind.Array
            && elemento.GetArrayLength() > 0;
    }

    public Usuario? BuscarPorAuthId(Guid authId)
    {
        SupabaseHttp.ValidarUuid(authId.ToString(), "auth_id");

        var elemento = _http.Enviar(
            HttpMethod.Get,
            $"rest/v1/profiles?select=*&auth_id=eq.{authId}&ativo=eq.true");

        return Mapear(_http.ObterUm(elemento));
    }

    private static Usuario? Mapear(System.Text.Json.JsonElement? elemento)
    {
        var dto = elemento is null ? null : SupabaseHttp.Desserializar<ProfileDto>(elemento.Value);

        return dto is null
            ? null
            : new Usuario(dto.Id, dto.Login, dto.Nome, string.Empty, dto.Ativo);
    }

    private static Usuario Mapear(ProfileDto dto) =>
        new(dto.Id, dto.Login, dto.Nome, string.Empty, dto.Ativo);
}
