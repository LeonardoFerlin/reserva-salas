using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Contrato de acesso aos usuários. A interface permite trocar a implementação
/// (SQLite, memória, outro banco) sem alterar os serviços que a utilizam.
/// </summary>
public interface IUsuarioRepositorio
{
    Usuario? BuscarPorLogin(string login);
}
