using ReservaSalas.Dominio;

namespace ReservaSalas.Interface;

/// <summary>
/// Guarda quem está logado durante a execução. O RF06 limpa o usuário
/// sem apagar nada do banco.
/// </summary>
public class Sessao
{
    public Usuario? UsuarioAtual { get; private set; }

    public bool Autenticado => UsuarioAtual is not null;

    public void Entrar(Usuario usuario)
    {
        UsuarioAtual = usuario;
    }

    public void Encerrar()
    {
        UsuarioAtual = null;
    }
}
