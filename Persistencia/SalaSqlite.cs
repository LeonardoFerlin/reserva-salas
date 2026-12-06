using Microsoft.Data.Sqlite;
using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Implementação ADO.NET do catálogo de salas sobre SQLite.
/// ValorHoraCentavos é convertido para decimal na leitura (RN02).
/// </summary>
public class SalaSqlite : ISalaRepositorio
{
    private readonly string _conexao;

    public SalaSqlite(string conexao)
    {
        _conexao = conexao;
    }

    public List<Sala> ListarAtivas()
    {
        var salas = new List<Sala>();

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT SalaId, Nome, Capacidade, Localizacao, ValorHoraCentavos, Ativa
            FROM Sala
            WHERE Ativa = 1
            ORDER BY Nome;
            """;

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            salas.Add(Mapear(reader));
        }

        return salas;
    }

    public List<Sala> ListarTodas()
    {
        var salas = new List<Sala>();

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT SalaId, Nome, Capacidade, Localizacao, ValorHoraCentavos, Ativa
            FROM Sala
            ORDER BY Nome;
            """;

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            salas.Add(Mapear(reader));
        }

        return salas;
    }

    public Sala? BuscarPorId(long salaId)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT SalaId, Nome, Capacidade, Localizacao, ValorHoraCentavos, Ativa
            FROM Sala
            WHERE SalaId = $salaId;
            """;
        cmd.Parameters.AddWithValue("$salaId", salaId);

        using var reader = cmd.ExecuteReader();

        if (!reader.Read())
        {
            return null;
        }

        return Mapear(reader);
    }

    private static Sala Mapear(SqliteDataReader reader)
    {
        return new Sala(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetInt32(2),
            reader.GetString(3),
            reader.GetInt64(4) / 100m,
            reader.GetBoolean(5));
    }
}
