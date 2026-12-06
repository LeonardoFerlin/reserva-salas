using ReservaSalas.Dominio;

namespace ReservaSalas.Servicos;

/// <summary>
/// Contrato de autenticação. Permite trocar o login local (SQLite) pelo
/// Supabase Auth sem alterar as telas.
/// </summary>
public interface IAutenticacaoService
{
    Usuario? Entrar(string login, string senha);
}
