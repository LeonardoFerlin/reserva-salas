namespace ReservaSalas.Dominio;

//Sala do catálogo, compartilhada entre os usuários
public record Sala(
    long SalaId,
    string Nome,
    int Capacidade,
    string Localizacao,
    decimal ValorHora,
    bool Ativa);
