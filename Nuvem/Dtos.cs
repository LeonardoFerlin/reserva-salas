using System.Text.Json.Serialization;

namespace ReservaSalas.Nuvem;

/// <summary>
/// DTOs ficam separados das entidades de domínio: os nomes snake_case e os
/// tipos da API (timestamptz, uuid, boolean) não vazam para as regras de negócio.
/// </summary>
public sealed record ProfileDto(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("auth_id")] Guid AuthId,
    [property: JsonPropertyName("login")] string Login,
    [property: JsonPropertyName("nome")] string Nome,
    [property: JsonPropertyName("perfil")] string Perfil,
    [property: JsonPropertyName("ativo")] bool Ativo);

public sealed record SalaDto(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("nome")] string Nome,
    [property: JsonPropertyName("capacidade")] int Capacidade,
    [property: JsonPropertyName("localizacao")] string Localizacao,
    [property: JsonPropertyName("valor_hora_centavos")] long ValorHoraCentavos,
    [property: JsonPropertyName("ativa")] bool Ativa);

public sealed record ReservaDto(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("sala_id")] long SalaId,
    [property: JsonPropertyName("usuario_id")] long UsuarioId,
    [property: JsonPropertyName("inicio")] DateTimeOffset Inicio,
    [property: JsonPropertyName("fim")] DateTimeOffset Fim,
    [property: JsonPropertyName("participantes")] int Participantes,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("criada_em")] DateTimeOffset CriadaEm);
