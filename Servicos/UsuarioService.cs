using System.Text.RegularExpressions;
using ReservaSalas.Dominio;
using ReservaSalas.Persistencia;

namespace ReservaSalas.Servicos;

// Regras de cadastro, edição e remoção de clientes.
public class UsuarioService
{
    private static readonly Regex FormatoLogin =
        new("^[a-z0-9._-]{3,30}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IUsuarioRepositorio _usuarios;
    private readonly IReservaRepositorio _reservas;

    public UsuarioService(IUsuarioRepositorio usuarios, IReservaRepositorio reservas)
    {
        _usuarios = usuarios;
        _reservas = reservas;
    }

    public long Cadastrar(string login, string nome, string senha)
    {
        var loginNormalizado = ValidarLogin(login);
        var nomeValidado = ValidarNome(nome);
        ValidarSenha(senha, loginNormalizado);

        if (_usuarios.LoginExiste(loginNormalizado))
        {
            throw new ArgumentException("Já existe um cliente com esse login.");
        }

        var senhaHash = SenhaHelper.Hash(senha);

        // A senha em texto só é usada pela implementação de nuvem; o SQLite grava o hash.
        return _usuarios.Inserir(loginNormalizado, nomeValidado, senha, senhaHash);
    }

    public IReadOnlyList<Usuario> Listar()
    {
        return _usuarios.ListarTodos();
    }

    public Usuario? BuscarPorId(long usuarioId)
    {
        return _usuarios.BuscarPorId(usuarioId);
    }

    public Usuario Atualizar(long usuarioId, string nome, string? novaSenha)
    {
        var atual = _usuarios.BuscarPorId(usuarioId)
            ?? throw new ArgumentException("Cliente não encontrado.");

        var nomeValidado = ValidarNome(nome);
        string? senhaHash = null;

        if (!string.IsNullOrWhiteSpace(novaSenha))
        {
            ValidarSenha(novaSenha, atual.Login);
            senhaHash = SenhaHelper.Hash(novaSenha);
        }

        if (!_usuarios.Atualizar(usuarioId, nomeValidado, novaSenha, senhaHash))
        {
            throw new InvalidOperationException("Não foi possível atualizar o cliente.");
        }

        return atual with { Nome = nomeValidado, SenhaHash = senhaHash ?? atual.SenhaHash };
    }

    public bool Remover(long usuarioId, long usuarioLogadoId)
    {
        if (usuarioId == usuarioLogadoId)
        {
            throw new InvalidOperationException("Você não pode remover o próprio cliente logado.");
        }

        var alvo = _usuarios.BuscarPorId(usuarioId)
            ?? throw new ArgumentException("Cliente não encontrado.");

        // A contagem antecipa a mensagem; o repositório repete a checagem de forma atômica.
        var quantidadeReservas = _reservas.ContarPorUsuario(usuarioId);

        if (quantidadeReservas > 0)
        {
            throw new InvalidOperationException(
                $"O cliente {alvo.Nome} possui {quantidadeReservas} reserva(s). Cancele-as antes de removê-lo.");
        }

        if (!_usuarios.Remover(usuarioId))
        {
            throw new InvalidOperationException(
                "Não foi possível remover o cliente: ele pode ter recebido uma reserva agora há pouco.");
        }

        return true;
    }

    private static string ValidarLogin(string login)
    {
        if (string.IsNullOrWhiteSpace(login))
        {
            throw new ArgumentException("Informe o login.");
        }

        var normalizado = login.Trim().ToLowerInvariant();

        if (!FormatoLogin.IsMatch(normalizado))
        {
            throw new ArgumentException(
                "O login deve ter de 3 a 30 caracteres usando letras, números, ponto, hífen ou sublinhado.");
        }

        return normalizado;
    }

    private static string ValidarNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException("Informe o nome do cliente.");
        }

        var normalizado = nome.Trim();

        if (normalizado.Length < 3 || normalizado.Length > 80)
        {
            throw new ArgumentException("O nome deve ter entre 3 e 80 caracteres.");
        }

        return normalizado;
    }

    private static void ValidarSenha(string senha, string login)
    {
        if (string.IsNullOrWhiteSpace(senha))
        {
            throw new ArgumentException("Informe a senha.");
        }

        if (senha.Length < 6)
        {
            throw new ArgumentException("A senha deve ter pelo menos 6 caracteres.");
        }

        if (senha.Length > 100)
        {
            throw new ArgumentException("A senha deve ter no máximo 100 caracteres.");
        }

        if (senha.Equals(login, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A senha não pode ser igual ao login.");
        }
    }
}
