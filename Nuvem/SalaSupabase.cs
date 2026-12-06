using ReservaSalas.Dominio;
using ReservaSalas.Persistencia;

namespace ReservaSalas.Nuvem;

/// <summary>
/// Catálogo de salas no Supabase. Leitura pública para autenticados; escrita
/// protegida por RLS (somente ADMIN).
/// </summary>
public sealed class SalaSupabase : ISalaRepositorio
{
    private readonly SupabaseHttp _http;

    public SalaSupabase(SupabaseHttp http)
    {
        _http = http;
    }

    public List<Sala> ListarAtivas() => Listar("rest/v1/salas?select=*&ativa=eq.true&order=nome.asc");

    public List<Sala> ListarTodas() => Listar("rest/v1/salas?select=*&order=nome.asc");

    public Sala? BuscarPorId(long salaId)
    {
        var elemento = _http.Enviar(
            HttpMethod.Get,
            $"rest/v1/salas?select=*&id=eq.{salaId}");

        var dto = _http.ObterUm(elemento) is { } encontrado
            ? SupabaseHttp.Desserializar<SalaDto>(encontrado)
            : null;

        return dto is null ? null : Mapear(dto);
    }

    private List<Sala> Listar(string caminho)
    {
        var elemento = _http.Enviar(HttpMethod.Get, caminho);

        return SupabaseHttp.DesserializarLista<SalaDto>(elemento)
            .Select(Mapear)
            .ToList();
    }

    private static Sala Mapear(SalaDto dto) =>
        new(dto.Id, dto.Nome, dto.Capacidade, dto.Localizacao, dto.ValorHoraCentavos / 100m, dto.Ativa);
}
