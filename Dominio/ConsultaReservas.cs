using ReservaSalas.Dominio;

namespace ReservaSalas.Dominio;

//Filtros da tela de reservas; a lista exibida é sempre derivada daqui
public record ConsultaReservas(
    string Texto = "",
    StatusReserva? Status = null,
    long? SalaId = null,
    DateTime? De = null,
    DateTime? Ate = null)
{
    public bool SemFiltros =>
        string.IsNullOrWhiteSpace(Texto)
        && Status is null
        && SalaId is null
        && De is null
        && Ate is null;

    public ConsultaReservas ComTexto(string texto) => this with { Texto = texto };

    public ConsultaReservas ComStatus(StatusReserva? status) => this with { Status = status };

    public ConsultaReservas ComSala(long? salaId) => this with { SalaId = salaId };

    public ConsultaReservas ComPeriodo(DateTime? de, DateTime? ate) => this with { De = de, Ate = ate };
}
