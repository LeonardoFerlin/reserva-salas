namespace ReservaSalas.Dominio;

//Usuário do sistema; a senha é guardada como hash e Ativo permite remoção lógica
public record Usuario(
    long UsuarioId,
    string Login,
    string Nome,
    string SenhaHash,
    bool Ativo = true);
