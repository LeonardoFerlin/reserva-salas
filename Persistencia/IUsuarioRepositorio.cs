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

    long Inserir(string login, string nome, string senha, string senhaHash);

    /// <summary>
    /// Atualiza nome e, se <paramref name="senhaHash"/> não for nulo, a senha.
    /// A senha em texto só é usada por implementações de nuvem (Supabase Auth).
    /// </summary>
    bool Atualizar(long usuarioId, string nome, string? senha, string? senhaHash);

    /// <summary>
    /// Remoção lógica e atômica: desativa o usuário somente se ele não tiver
    /// reservas. Retorna false se não existe, já está inativo ou possui reservas.
    /// </summary>
    bool Remover(long usuarioId);
}
