namespace ReservaSalas.Dominio;

/// <summary>
/// Sala de reunião do catálogo, compartilhada por todos os usuários (RN06).
/// </summary>
public record Sala(
    long SalaId,
    string Nome,
    int Capacidade,
    string Localizacao,
    decimal ValorHora,
    bool Ativa);
