using System.Security.Cryptography;
using System.Text;

namespace ReservaSalas.Servicos;

//Hash SHA-256 da senha.
public static class SenhaHelper
{
    public static string Hash(string senha)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(senha);

        var bytes = Encoding.UTF8.GetBytes(senha);
        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}
