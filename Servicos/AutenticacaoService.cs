using ReservaSalas.Dominio;
using ReservaSalas.Persistencia;

namespace ReservaSalas.Servicos;

/// <summary>
/// Regras de autenticação (RF01). Retorna null para qualquer falha, sem
/// revelar se o login existe ou se a senha está errada.
/// </summary>
public class AutenticacaoService : IAutenticacaoService
{
    private readonly IUsuarioRepositorio _usuarios;

    public AutenticacaoService(IUsuarioRepositorio usuarios)
    {
        _usuarios = usuarios;
    }

    public Usuario? Entrar(string login, string senha)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(senha))
        {
            return null;
        }

        var usuario = _usuarios.BuscarPorLogin(login.Trim());

        if (usuario is null)
        {
            return null;
        }

        var senhaHash = SenhaHelper.Hash(senha);

        return usuario.SenhaHash == senhaHash ? usuario : null;
    }
}
