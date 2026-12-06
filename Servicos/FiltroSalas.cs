using ReservaSalas.Dominio;

namespace ReservaSalas.Servicos;

/// <summary>
/// Filtro puro do catálogo de salas por capacidade, localização e valor.
/// </summary>
public static class FiltroSalas
{
    public static List<Sala> Filtrar(
        IEnumerable<Sala> salas,
        int? capacidadeMinima = null,
        string? localizacao = null,
        decimal? valorMaximo = null)
    {
        return salas
            .Where(sala => capacidadeMinima is null || sala.Capacidade >= capacidadeMinima)
            .Where(sala => valorMaximo is null || sala.ValorHora <= valorMaximo)
            .Where(sala => FiltroTexto.Contem(sala.Localizacao, localizacao)
                || FiltroTexto.Contem(sala.Nome, localizacao))
            .OrderBy(sala => sala.Nome)
            .ToList();
    }
}
