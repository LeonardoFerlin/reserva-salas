using ReservaSalas.Dominio;

namespace ReservaSalas.Interface;

//Usuário logado durante a execução; sair limpa a sessão sem apagar nada do banco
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
