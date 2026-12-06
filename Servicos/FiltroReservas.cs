using ReservaSalas.Dominio;

namespace ReservaSalas.Servicos;

/// <summary>
/// Filtragem e ordenação puramente em memória. Não conhece SQLite nem console,
/// por isso pode ser reutilizada pela tela, por um teste ou por outro repositório.
/// </summary>
public static class FiltroReservas
{
    public static List<Reserva> Filtrar(
        IEnumerable<Reserva> reservas,
        ConsultaReservas consulta,
        IReadOnlyDictionary<long, string>? nomesSalas = null)
    {
        var filtradas = reservas.Where(reserva => Atende(reserva, consulta, nomesSalas));

        return filtradas.OrderBy(reserva => reserva.Inicio).ToList();
    }

    private static bool Atende(
        Reserva reserva,
        ConsultaReservas consulta,
        IReadOnlyDictionary<long, string>? nomesSalas)
    {
        if (consulta.Status is not null && reserva.Status != consulta.Status)
        {
            return false;
        }

        if (consulta.SalaId is not null && reserva.SalaId != consulta.SalaId)
        {
            return false;
        }

        if (consulta.De is not null && reserva.Inicio < consulta.De)
        {
            return false;
        }

        if (consulta.Ate is not null && reserva.Inicio > consulta.Ate)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(consulta.Texto))
        {
            return true;
        }

        var nomeSala = nomesSalas is not null && nomesSalas.TryGetValue(reserva.SalaId, out var nome)
            ? nome
            : string.Empty;

        return FiltroTexto.Contem(nomeSala, consulta.Texto)
            || FiltroTexto.Contem(reserva.Status.ToString(), consulta.Texto)
            || FiltroTexto.Contem(reserva.Inicio.ToString("dd/MM/yyyy HH:mm"), consulta.Texto);
    }
}
