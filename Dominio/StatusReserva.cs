namespace ReservaSalas.Dominio;

/// <summary>
/// Situação de uma reserva. Toda reserva nasce <see cref="Pendente"/>
/// e só vira <see cref="Confirmada"/> por ação do próprio dono (RF05).
/// </summary>
public enum StatusReserva
{
    Pendente,
    Confirmada
}
