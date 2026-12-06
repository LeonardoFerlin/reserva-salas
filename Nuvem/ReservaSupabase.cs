using System.Net;
using System.Text.Json;
using ReservaSalas.Dominio;
using ReservaSalas.Persistencia;

namespace ReservaSalas.Nuvem;

/// <summary>
/// Reservas no Supabase. A sobreposição é garantida pela constraint de exclusão
/// do Postgres (tstzrange + GiST); a API só precisa tratar o 409 como "ocupado".
/// </summary>
public sealed class ReservaSupabase : IReservaRepositorio
{
    private readonly SupabaseHttp _http;

    public ReservaSupabase(SupabaseHttp http)
    {
        _http = http;
    }

    public List<Reserva> ListarPorSala(long salaId) => Listar(
        $"rest/v1/reservas?select=*&sala_id=eq.{salaId}&status=in.(PENDENTE,CONFIRMADA)&order=inicio.asc");

    public List<Reserva> ListarPendentesDoUsuario(long usuarioId) => Listar(
        $"rest/v1/reservas?select=*&usuario_id=eq.{usuarioId}&status=eq.PENDENTE&order=inicio.asc");

    public List<Reserva> ListarDoUsuario(long usuarioId) => Listar(
        $"rest/v1/reservas?select=*&usuario_id=eq.{usuarioId}&order=inicio.asc");

    public Reserva? BuscarPorId(long reservaId)
    {
        var elemento = _http.Enviar(
            HttpMethod.Get,
            $"rest/v1/reservas?select=*&id=eq.{reservaId}");

        var dto = _http.ObterUm(elemento) is { } encontrado
            ? SupabaseHttp.Desserializar<ReservaDto>(encontrado)
            : null;

        return dto is null ? null : Mapear(dto);
    }

    public long? Inserir(long salaId, long usuarioId, DateTime inicio, DateTime fim, int participantes)
    {
        try
        {
            var elemento = _http.Enviar(
                HttpMethod.Post,
                "rest/v1/reservas?select=*",
                new
                {
                    sala_id = salaId,
                    usuario_id = usuarioId,
                    inicio = new DateTimeOffset(inicio).ToString("o"),
                    fim = new DateTimeOffset(fim).ToString("o"),
                    participantes,
                    status = "PENDENTE"
                },
                prefer: "return=representation");

            var dto = SupabaseHttp.DesserializarLista<ReservaDto>(elemento).FirstOrDefault();
            return dto?.Id;
        }
        catch (SupabaseException ex) when (ex.Status == HttpStatusCode.Conflict)
        {
            // Constraint de exclusão: horário já ocupado.
            return null;
        }
    }

    public bool Confirmar(long reservaId, long usuarioId)
    {
        var elemento = _http.Enviar(
            HttpMethod.Patch,
            $"rest/v1/reservas?id=eq.{reservaId}&usuario_id=eq.{usuarioId}&status=eq.PENDENTE&select=*",
            new { status = "CONFIRMADA" },
            prefer: "return=representation");

        return TemRegistro(elemento);
    }

    public bool Cancelar(long reservaId, long usuarioId)
    {
        var elemento = _http.Enviar(
            HttpMethod.Delete,
            $"rest/v1/reservas?id=eq.{reservaId}&usuario_id=eq.{usuarioId}&status=eq.PENDENTE&select=*",
            prefer: "return=representation");

        return TemRegistro(elemento);
    }

    public int ContarPorUsuario(long usuarioId)
    {
        var elemento = _http.Enviar(
            HttpMethod.Get,
            $"rest/v1/reservas?select=id&usuario_id=eq.{usuarioId}");

        return elemento.ValueKind == JsonValueKind.Array ? elemento.GetArrayLength() : 0;
    }

    private List<Reserva> Listar(string caminho)
    {
        var elemento = _http.Enviar(HttpMethod.Get, caminho);

        return SupabaseHttp.DesserializarLista<ReservaDto>(elemento)
            .Select(Mapear)
            .ToList();
    }

    private static bool TemRegistro(JsonElement elemento) =>
        elemento.ValueKind == JsonValueKind.Array && elemento.GetArrayLength() > 0;

    private static Reserva Mapear(ReservaDto dto) => new(
        dto.Id,
        dto.SalaId,
        dto.UsuarioId,
        dto.Inicio.LocalDateTime,
        dto.Fim.LocalDateTime,
        dto.Participantes,
        Enum.Parse<StatusReserva>(dto.Status, ignoreCase: true),
        dto.CriadaEm.LocalDateTime);
}
