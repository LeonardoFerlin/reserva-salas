using ReservaSalas.Dominio;

namespace ReservaSalas.Persistencia;

//Listar todas as salas inclui as inativas
public interface ISalaRepositorio
{
    List<Sala> ListarAtivas();

    List<Sala> ListarTodas();

    Sala? BuscarPorId(long salaId);
}
