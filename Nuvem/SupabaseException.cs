using System.Net;

namespace ReservaSalas.Nuvem;

/// <summary>
/// Erro de integração com a nuvem. Herda de InvalidOperationException para
/// ser tratado pelo mesmo catch das regras de negócio no Menu.
/// </summary>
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

    /// <summary>
    /// Indica falha temporária (rede, timeout, 429 ou 5xx). A tela usa isso para
    /// manter o formulário aberto e oferecer nova tentativa sem perder os dados.
    /// </summary>
    public bool Transitoria { get; }
}
