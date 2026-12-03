using ReservaSalas.Persistencia;

namespace ReservaSalas.Servicos;

/// <summary>
/// Validações de negócio da reserva (RF04, RF05, RF07) antes de tocar no banco.
/// As mensagens lançadas como ArgumentException/InvalidOperationException são
/// apresentadas ao usuário pelo Menu.
/// </summary>
public class ReservaService
{
    private readonly IReservaRepositorio _reservas;
    private readonly ISalaRepositorio _salas;

    public ReservaService(IReservaRepositorio reservas, ISalaRepositorio salas)
    {
        _reservas = reservas;
        _salas = salas;
    }

    public long Reservar(long usuarioId, long salaId, DateTime inicio, DateTime fim, int participantes)
    {
        if (inicio >= fim)
        {
            throw new ArgumentException("O início deve ser anterior ao fim.");
        }

        if (inicio < DateTime.Now)
        {
            throw new ArgumentException("O início da reserva não pode estar no passado.");
        }

        if (participantes <= 0)
        {
            throw new ArgumentException("A quantidade de participantes deve ser maior que zero.");
        }

        var sala = _salas.BuscarPorId(salaId);

        if (sala is null)
        {
            throw new ArgumentException("Sala não encontrada.");
        }

        if (!sala.Ativa)
        {
            throw new ArgumentException("Esta sala está inativa e não pode ser reservada.");
        }

        if (participantes > sala.Capacidade)
        {
            throw new ArgumentException(
                $"A sala {sala.Nome} comporta no máximo {sala.Capacidade} participantes.");
        }

        var reservaId = _reservas.Inserir(salaId, usuarioId, inicio, fim, participantes);

        if (reservaId is null)
        {
            throw new InvalidOperationException("Horário indisponível: já existe reserva nesse período.");
        }

        return reservaId.Value;
    }

    public bool Confirmar(long reservaId, long usuarioId)
    {
        return _reservas.Confirmar(reservaId, usuarioId);
    }

    public bool Cancelar(long reservaId, long usuarioId)
    {
        return _reservas.Cancelar(reservaId, usuarioId);
    }
}
