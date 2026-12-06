using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Contrato de acesso ao catálogo de salas.
/// </summary>
public interface ISalaRepositorio
{
    List<Sala> ListarAtivas();

    /// <summary>Todas as salas, inclusive inativas (usada para nomes e detalhes).</summary>
    List<Sala> ListarTodas();

    Sala? BuscarPorId(long salaId);
}
