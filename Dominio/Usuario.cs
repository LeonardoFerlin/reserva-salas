namespace ReservaSalas.Dominio;

/// <summary>
/// Usuário que pode autenticar no sistema.
/// A senha nunca é guardada em texto puro: <see cref="SenhaHash"/> recebe
/// o hash SHA-256 calculado por <c>SenhaHelper</c>.
/// <see cref="Ativo"/> permite remoção lógica sem apagar o histórico.
/// </summary>
public record Usuario(
    long UsuarioId,
    string Login,
    string Nome,
    string SenhaHash,
    bool Ativo = true);
