using System.Net;
using ReservaSalas.Dominio;
using ReservaSalas.Servicos;

namespace ReservaSalas.Nuvem;

//Login via Supabase Auth mantendo o mesmo contrato do login local
public sealed class SupabaseAutenticacaoService : IAutenticacaoService
{
    private readonly SupabaseAuth _auth;
    private readonly SupabaseUsuarioRepositorio _usuarios;

    public SupabaseAutenticacaoService(SupabaseAuth auth, SupabaseUsuarioRepositorio usuarios)
    {
        _auth = auth;
        _usuarios = usuarios;
    }

    public Usuario? Entrar(string login, string senha)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(senha))
        {
            return null;
        }

        try
        {
            var authId = _auth.Entrar(login, senha);
            var usuario = _usuarios.BuscarPorAuthId(authId);

            // O Auth pode autenticar sem profile; o erro deixa claro o que falta.
            return usuario ?? throw new SupabaseException(
                "Login autenticado, mas o perfil correspondente não existe no Supabase. " +
                "Crie o registro em profiles para este usuário.");
        }
        // 400/401 = credenciais inválidas; o menu mostra a mesma mensagem do modo local.
        catch (SupabaseException ex) when (ex.Status is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
        {
            return null;
        }
    }
}
