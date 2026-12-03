using System.Security.Cryptography;
using System.Text;

namespace ReservaSalas.Servicos;

/// <summary>
/// Gera o hash SHA-256 da senha. O banco nunca guarda a senha em texto puro.
/// Observação: SHA-256 sem salt é suficiente para o exercício, mas em um sistema
/// real deveríamos usar PBKDF2, BCrypt ou Argon2.
/// </summary>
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
