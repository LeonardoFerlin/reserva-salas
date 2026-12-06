using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

//Inserir devolve null quando o horário já está ocupado
public interface IReservaRepositorio
{
    List<Reserva> ListarPorSala(long salaId);

    List<Reserva> ListarPendentesDoUsuario(long usuarioId);

    List<Reserva> ListarDoUsuario(long usuarioId);

    Reserva? BuscarPorId(long reservaId);

    long? Inserir(long salaId, long usuarioId, DateTime inicio, DateTime fim, int participantes);

    bool Confirmar(long reservaId, long usuarioId);

    bool Cancelar(long reservaId, long usuarioId);

    int ContarPorUsuario(long usuarioId);
}
