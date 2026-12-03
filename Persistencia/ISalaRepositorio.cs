using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Contrato de acesso ao catálogo de salas.
/// </summary>
public interface ISalaRepositorio
{
    List<Sala> ListarAtivas();

    Sala? BuscarPorId(long salaId);
}
