using System.Net;

namespace ReservaSalas.Nuvem;

// Erro de integração com a nuvem; Transitoria indica que a tela pode oferecer nova tentativa
public class SupabaseException : InvalidOperationException
{
    public SupabaseException(
        string message,
        HttpStatusCode? status = null,
        Exception? inner = null,
        bool transitoria = false)
        : base(message, inner)
    {
        Status = status;
        Transitoria = transitoria;
    }

    public HttpStatusCode? Status { get; }

    public bool Transitoria { get; }
}
