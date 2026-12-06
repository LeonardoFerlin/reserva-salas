using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Contrato de acesso aos usuários. A interface permite trocar a implementação
/// (SQLite, memória, outro banco) sem alterar os serviços que a utilizam.
/// </summary>
public interface IUsuarioRepositorio
{
    Usuario? BuscarPorLogin(string login);

    Usuario? BuscarPorId(long usuarioId);

    List<Usuario> ListarTodos();

    bool LoginExiste(string login);

    long Inserir(string login, string nome, string senhaHash);

    /// <summary>Atualiza nome e, se <paramref name="senhaHash"/> não for nulo, a senha.</summary>
    bool Atualizar(long usuarioId, string nome, string? senhaHash);

    bool Remover(long usuarioId);
}
