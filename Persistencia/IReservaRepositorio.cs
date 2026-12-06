using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Contrato de acesso às reservas.
/// </summary>
public interface IReservaRepositorio
{
    /// <summary>Reservas PENDENTE/CONFIRMADA de uma sala, em ordem de início (RF03).</summary>
    List<Reserva> ListarPorSala(long salaId);

    /// <summary>Reservas PENDENTE do usuário informado (RF05).</summary>
    List<Reserva> ListarPendentesDoUsuario(long usuarioId);

    /// <summary>
    /// Insere uma reserva PENDENTE somente se não houver sobreposição na mesma sala.
    /// Retorna o ReservaId gerado ou null quando o horário está ocupado (RF04).
    /// </summary>
    long? Inserir(long salaId, long usuarioId, DateTime inicio, DateTime fim, int participantes);

    /// <summary>Confirma a reserva do próprio usuário. Retorna false se nada foi alterado (RF05).</summary>
    bool Confirmar(long reservaId, long usuarioId);

    /// <summary>Cancela a reserva PENDENTE do próprio usuário. Retorna false se nada foi alterado (RF07).</summary>
    bool Cancelar(long reservaId, long usuarioId);

    /// <summary>Quantidade de reservas do usuário (usada antes de removê-lo).</summary>
    int ContarPorUsuario(long usuarioId);
}
