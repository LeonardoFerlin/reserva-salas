using Microsoft.Data.Sqlite;
using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Implementação ADO.NET do repositório de usuários sobre SQLite.
/// </summary>
public class UsuarioSqlite : IUsuarioRepositorio
{
    private readonly string _conexao;

    public UsuarioSqlite(string conexao)
    {
        _conexao = conexao;
    }

    public Usuario? BuscarPorLogin(string login)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT UsuarioId, Login, Nome, SenhaHash
            FROM Usuario
            WHERE Login = $login;
            """;
        cmd.Parameters.AddWithValue("$login", login);

        using var reader = cmd.ExecuteReader();

        if (!reader.Read())
        {
            return null;
        }

        return new Usuario(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3));
    }
}
