namespace ReservaSalas.Dominio;

/// <summary>
/// Reserva de uma sala por um usuário, em um intervalo de tempo.
/// Nasce com <see cref="StatusReserva.Pendente"/> e é confirmada pelo dono.
/// </summary>
public record Reserva(
    long ReservaId,
    long SalaId,
    long UsuarioId,
    DateTime Inicio,
    DateTime Fim,
    int Participantes,
    StatusReserva Status,
    DateTime CriadaEm);
