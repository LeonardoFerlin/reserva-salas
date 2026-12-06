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
    private readonly object _travaEnvio = new();
    private (long UsuarioId, long SalaId, DateTime Inicio, DateTime Fim, int Participantes, DateTime Quando)? _ultimoEnvio;

    public ReservaService(IReservaRepositorio reservas, ISalaRepositorio salas)
    {
        _reservas = reservas;
        _salas = salas;
    }

    public long Reservar(long usuarioId, long salaId, DateTime inicio, DateTime fim, int participantes)
    {
        // Prevenção de duplo envio: dois pedidos idênticos em sequência (duplo
        // clique/Enter) não podem virar duas reservas. Na nuvem, a constraint de
        // exclusão do Postgres é a segunda barreira.
        lock (_travaEnvio)
        {
            var agora = DateTime.UtcNow;

            if (_ultimoEnvio is { } ultimo
                && agora - ultimo.Quando < TimeSpan.FromSeconds(5)
                && ultimo.UsuarioId == usuarioId
                && ultimo.SalaId == salaId
                && ultimo.Inicio == inicio
                && ultimo.Fim == fim
                && ultimo.Participantes == participantes)
            {
                throw new InvalidOperationException(
                    "Este mesmo pedido já foi registrado agora há pouco. Aguarde alguns segundos para evitar uma reserva duplicada.");
            }
        }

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

        lock (_travaEnvio)
        {
            _ultimoEnvio = (usuarioId, salaId, inicio, fim, participantes, DateTime.UtcNow);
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
