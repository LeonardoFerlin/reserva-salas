namespace ReservaSalas.Dominio;

//Reserva de uma sala em um intervalo; nasce pendente e é confirmada pelo dono
public record Reserva(
    long ReservaId,
    long SalaId,
    long UsuarioId,
    DateTime Inicio,
    DateTime Fim,
    int Participantes,
    StatusReserva Status,
    DateTime CriadaEm);
