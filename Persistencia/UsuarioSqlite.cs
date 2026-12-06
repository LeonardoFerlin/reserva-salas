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

        return reader.Read() ? Mapear(reader) : null;
    }

    public Usuario? BuscarPorId(long usuarioId)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT UsuarioId, Login, Nome, SenhaHash
            FROM Usuario
            WHERE UsuarioId = $usuarioId;
            """;
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);

        using var reader = cmd.ExecuteReader();

        return reader.Read() ? Mapear(reader) : null;
    }

    public List<Usuario> ListarTodos()
    {
        var usuarios = new List<Usuario>();

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT UsuarioId, Login, Nome, SenhaHash
            FROM Usuario
            ORDER BY Nome COLLATE NOCASE;
            """;

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            usuarios.Add(Mapear(reader));
        }

        return usuarios;
    }

    public bool LoginExiste(string login)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Usuario WHERE Login = $login;";
        cmd.Parameters.AddWithValue("$login", login);

        var total = (long)cmd.ExecuteScalar()!;

        return total > 0;
    }

    public long Inserir(string login, string nome, string senhaHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);
        ArgumentException.ThrowIfNullOrWhiteSpace(senhaHash);

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Usuario (Login, Nome, SenhaHash)
            VALUES ($login, $nome, $senhaHash)
            RETURNING UsuarioId;
            """;
        cmd.Parameters.AddWithValue("$login", login);
        cmd.Parameters.AddWithValue("$nome", nome);
        cmd.Parameters.AddWithValue("$senhaHash", senhaHash);

        try
        {
            return (long)cmd.ExecuteScalar()!;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            // 19 = SQLITE_CONSTRAINT (aqui, violação do UNIQUE em Login).
            throw new InvalidOperationException("Já existe um cliente com esse login.");
        }
    }

    public bool Atualizar(long usuarioId, string nome, string? senhaHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            UPDATE Usuario
            SET Nome = $nome,
                SenhaHash = COALESCE($senhaHash, SenhaHash)
            WHERE UsuarioId = $usuarioId;
            """;
        cmd.Parameters.AddWithValue("$nome", nome);
        cmd.Parameters.AddWithValue("$senhaHash", (object?)senhaHash ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);

        return cmd.ExecuteNonQuery() == 1;
    }

    public bool Remover(long usuarioId)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM Usuario WHERE UsuarioId = $usuarioId;";
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);

        return cmd.ExecuteNonQuery() == 1;
    }

    private static Usuario Mapear(SqliteDataReader reader)
    {
        return new Usuario(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3));
    }
}
