using System.Globalization;
using Microsoft.Data.Sqlite;
using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Implementação ADO.NET das reservas sobre SQLite.
/// Datas são gravadas como TEXT no formato ISO 8601 (RN03) e o conflito de
/// horário é resolvido por uma única instrução INSERT ... WHERE NOT EXISTS (RN05).
/// </summary>
public class ReservaSqlite : IReservaRepositorio
{
    private const string FormatoData = "yyyy-MM-dd HH:mm:ss";

    private readonly string _conexao;

    public ReservaSqlite(string conexao)
    {
        _conexao = conexao;
    }

    public List<Reserva> ListarPorSala(long salaId)
    {
        var reservas = new List<Reserva>();

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT ReservaId, SalaId, UsuarioId, Inicio, Fim, Participantes, Status, CriadaEm
            FROM Reserva
            WHERE SalaId = $salaId
              AND Status IN ('PENDENTE', 'CONFIRMADA')
            ORDER BY Inicio;
            """;
        cmd.Parameters.AddWithValue("$salaId", salaId);

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            reservas.Add(Mapear(reader));
        }

        return reservas;
    }

    public List<Reserva> ListarPendentesDoUsuario(long usuarioId)
    {
        var reservas = new List<Reserva>();

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT ReservaId, SalaId, UsuarioId, Inicio, Fim, Participantes, Status, CriadaEm
            FROM Reserva
            WHERE UsuarioId = $usuarioId
              AND Status = 'PENDENTE'
            ORDER BY Inicio;
            """;
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            reservas.Add(Mapear(reader));
        }

        return reservas;
    }

    public List<Reserva> ListarDoUsuario(long usuarioId)
    {
        var reservas = new List<Reserva>();

        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT ReservaId, SalaId, UsuarioId, Inicio, Fim, Participantes, Status, CriadaEm
            FROM Reserva
            WHERE UsuarioId = $usuarioId
            ORDER BY Inicio;
            """;
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            reservas.Add(Mapear(reader));
        }

        return reservas;
    }

    public Reserva? BuscarPorId(long reservaId)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            SELECT ReservaId, SalaId, UsuarioId, Inicio, Fim, Participantes, Status, CriadaEm
            FROM Reserva
            WHERE ReservaId = $reservaId;
            """;
        cmd.Parameters.AddWithValue("$reservaId", reservaId);

        using var reader = cmd.ExecuteReader();

        return reader.Read() ? Mapear(reader) : null;
    }

    public long? Inserir(long salaId, long usuarioId, DateTime inicio, DateTime fim, int participantes)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Reserva (SalaId, UsuarioId, Inicio, Fim, Participantes, Status, CriadaEm)
            SELECT $salaId, $usuarioId, $inicio, $fim, $participantes, 'PENDENTE', $criadaEm
            WHERE NOT EXISTS (
                SELECT 1
                FROM Reserva
                WHERE SalaId = $salaId
                  AND Status IN ('PENDENTE', 'CONFIRMADA')
                  AND NOT (Fim <= $inicio OR Inicio >= $fim)
            )
            RETURNING ReservaId;
            """;
        cmd.Parameters.AddWithValue("$salaId", salaId);
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);
        cmd.Parameters.AddWithValue("$inicio", Formatar(inicio));
        cmd.Parameters.AddWithValue("$fim", Formatar(fim));
        cmd.Parameters.AddWithValue("$participantes", participantes);
        cmd.Parameters.AddWithValue("$criadaEm", Formatar(DateTime.Now));

        var resultado = cmd.ExecuteScalar();

        return resultado is null ? null : (long)resultado;
    }

    public bool Confirmar(long reservaId, long usuarioId)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            UPDATE Reserva
            SET Status = 'CONFIRMADA'
            WHERE ReservaId = $reservaId
              AND UsuarioId = $usuarioId
              AND Status = 'PENDENTE';
            """;
        cmd.Parameters.AddWithValue("$reservaId", reservaId);
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);

        return cmd.ExecuteNonQuery() == 1;
    }

    public bool Cancelar(long reservaId, long usuarioId)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = """
            DELETE FROM Reserva
            WHERE ReservaId = $reservaId
              AND UsuarioId = $usuarioId
              AND Status = 'PENDENTE';
            """;
        cmd.Parameters.AddWithValue("$reservaId", reservaId);
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);

        return cmd.ExecuteNonQuery() == 1;
    }

    public int ContarPorUsuario(long usuarioId)
    {
        using var con = new SqliteConnection(_conexao);
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM Reserva WHERE UsuarioId = $usuarioId;";
        cmd.Parameters.AddWithValue("$usuarioId", usuarioId);

        return (int)(long)cmd.ExecuteScalar()!;
    }

    private static Reserva Mapear(SqliteDataReader reader)
    {
        return new Reserva(
            reader.GetInt64(0),
            reader.GetInt64(1),
            reader.GetInt64(2),
            LerData(reader.GetString(3)),
            LerData(reader.GetString(4)),
            reader.GetInt32(5),
            Enum.Parse<StatusReserva>(reader.GetString(6), ignoreCase: true),
            LerData(reader.GetString(7)));
    }

    private static string Formatar(DateTime data)
    {
        return data.ToString(FormatoData, CultureInfo.InvariantCulture);
    }

    private static DateTime LerData(string texto)
    {
        return DateTime.ParseExact(texto, FormatoData, CultureInfo.InvariantCulture);
    }
}
