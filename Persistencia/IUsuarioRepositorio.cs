using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

//Acesso aos usuários; a senha em texto só é usada pela implementação de nuvem
public interface IUsuarioRepositorio
{
    Usuario? BuscarPorLogin(string login);

    Usuario? BuscarPorId(long usuarioId);

    List<Usuario> ListarTodos();

    bool LoginExiste(string login);

    long Inserir(string login, string nome, string senha, string senhaHash);

    bool Atualizar(long usuarioId, string nome, string? senha, string? senhaHash);

    //Desativa o usuário se ele não tiver reservas; retorna false caso contrário
    bool Remover(long usuarioId);
}
