using ReservaSalas.Dominio;
using ReservaSalas.Servicos;

namespace ReservaSalas.Interface;

/// <summary>
/// Telas de cadastro, listagem, edição e remoção de clientes (usuários).
/// As exceções de negócio são tratadas aqui para que um erro em um formulário
/// volte ao submenu, sem derrubar a sessão nem o programa.
/// </summary>
public class MenuUsuarios
{
    private readonly UsuarioService _usuarios;
    private readonly Sessao _sessao;
    private readonly AppState _estado;

    public MenuUsuarios(UsuarioService usuarios, Sessao sessao, AppState estado)
    {
        _usuarios = usuarios;
        _sessao = sessao;
        _estado = estado;
    }

    public void Executar()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Gerenciar clientes ===");
            Console.WriteLine("1 - Cadastrar cliente");
            Console.WriteLine("2 - Listar clientes");
            Console.WriteLine("3 - Editar cliente");
            Console.WriteLine("4 - Remover cliente");
            Console.WriteLine("0 - Voltar ao menu principal");
            Console.Write("Opção: ");

            var opcao = Console.ReadLine();

            if (opcao is null || opcao == "0")
            {
                return;
            }

            try
            {
                switch (opcao)
                {
                    case "1":
                        Cadastrar();
                        break;
                    case "2":
                        Listar();
                        break;
                    case "3":
                        Editar();
                        break;
                    case "4":
                        Remover();
                        break;
                    default:
                        throw new ArgumentException("Opção inválida.");
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                Console.WriteLine();
                Console.WriteLine($"Atenção: {ex.Message}");
                EntradaConsole.Pausar();
            }
        }
    }

    private void Cadastrar()
    {
        Console.WriteLine();
        Console.WriteLine("--- Novo cliente ---");

        var login = EntradaConsole.LerTexto("Login: ");
        var nome = EntradaConsole.LerTexto("Nome: ");
        var senha = EntradaConsole.LerSenha("Senha: ");
        var confirmacao = EntradaConsole.LerSenha("Repita a senha: ");

        if (senha != confirmacao)
        {
            throw new ArgumentException("As senhas não conferem.");
        }

        var usuarioId = _usuarios.Cadastrar(login, nome, senha);

        _estado.NotificarAtualizacao();

        Console.WriteLine();
        Console.WriteLine($"Cliente cadastrado com sucesso (Id {usuarioId}).");
        EntradaConsole.Pausar();
    }

    private void Listar()
    {
        var termo = EntradaConsole.LerTextoOpcional("Filtrar por nome/login (Enter = todos): ");
        var usuarios = _usuarios.Listar()
            .Where(usuario => FiltroTexto.Contem(usuario.Nome, termo)
                || FiltroTexto.Contem(usuario.Login, termo))
            .ToList();

        Console.WriteLine();
        Console.WriteLine("--- Clientes cadastrados ---");

        if (usuarios.Count == 0)
        {
            Console.WriteLine("Nenhum cliente cadastrado.");
            EntradaConsole.Pausar();
            return;
        }

        Console.WriteLine($"{"Id",-4} {"Login",-20} {"Nome",-35}");
        Console.WriteLine(new string('-', 61));

        var usuarioAtualId = _sessao.UsuarioAtual?.UsuarioId;

        foreach (var usuario in usuarios)
        {
            var marca = usuario.UsuarioId == usuarioAtualId ? " (você)" : string.Empty;
            Console.WriteLine($"{usuario.UsuarioId,-4} {usuario.Login,-20} {usuario.Nome + marca,-35}");
        }

        Console.WriteLine();
        Console.WriteLine($"Total: {usuarios.Count} cliente(s).");
        EntradaConsole.Pausar();
    }

    private void Editar()
    {
        var usuarios = _usuarios.Listar();

        Console.WriteLine();
        Console.WriteLine("--- Editar cliente ---");

        if (usuarios.Count == 0)
        {
            Console.WriteLine("Nenhum cliente cadastrado.");
            EntradaConsole.Pausar();
            return;
        }

        MostrarTabela(usuarios);

        var usuarioId = EntradaConsole.LerLong("Id do cliente a editar: ");
        var atual = _usuarios.BuscarPorId(usuarioId)
            ?? throw new ArgumentException("Cliente não encontrado.");

        Console.WriteLine($"Editando {atual.Login} — deixe em branco para manter o valor atual.");
        Console.WriteLine("Digite 0 em um campo para cancelar a edição.");

        var nome = EntradaConsole.LerTextoComPadrao($"Nome [{atual.Nome}]: ", atual.Nome);
        var novaSenha = EntradaConsole.LerSenha("Nova senha (Enter para manter): ");

        if (nome == "0" || novaSenha == "0")
        {
            if (EntradaConsole.Confirmar("Descartar as alterações?", padrao: true))
            {
                Console.WriteLine("Edição cancelada.");
                EntradaConsole.Pausar();
                return;
            }
        }

        if (!string.IsNullOrWhiteSpace(novaSenha))
        {
            var confirmacao = EntradaConsole.LerSenha("Repita a nova senha: ");

            if (novaSenha != confirmacao)
            {
                throw new ArgumentException("As senhas não conferem.");
            }
        }

        var atualizado = _usuarios.Atualizar(usuarioId, nome, novaSenha);
        var trocouSenha = string.IsNullOrWhiteSpace(novaSenha) ? "não" : "sim";

        _estado.NotificarAtualizacao();

        Console.WriteLine();
        Console.WriteLine($"Cliente {atualizado.Login} atualizado. Senha alterada: {trocouSenha}.");
        EntradaConsole.Pausar();
    }

    private void Remover()
    {
        var usuarios = _usuarios.Listar();
        var usuarioAtual = _sessao.UsuarioAtual
            ?? throw new InvalidOperationException("Nenhum usuário autenticado.");

        Console.WriteLine();
        Console.WriteLine("--- Remover cliente ---");

        if (usuarios.Count == 0)
        {
            Console.WriteLine("Nenhum cliente cadastrado.");
            EntradaConsole.Pausar();
            return;
        }

        MostrarTabela(usuarios);

        var usuarioId = EntradaConsole.LerLong("Id do cliente a remover: ");
        var alvo = _usuarios.BuscarPorId(usuarioId)
            ?? throw new ArgumentException("Cliente não encontrado.");

        // Regra antecipada na tela, além da validação no serviço.
        if (alvo.UsuarioId == usuarioAtual.UsuarioId)
        {
            throw new InvalidOperationException("Você não pode remover o próprio cliente logado.");
        }

        Console.Write($"Confirma remover o cliente {alvo.Nome} ({alvo.Login})? (S/N): ");
        var resposta = Console.ReadLine();

        if (resposta is null || !resposta.Trim().Equals("S", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Remoção cancelada.");
            EntradaConsole.Pausar();
            return;
        }

        _usuarios.Remover(usuarioId, usuarioAtual.UsuarioId);

        _estado.NotificarAtualizacao();

        Console.WriteLine($"Cliente {alvo.Login} removido.");
        EntradaConsole.Pausar();
    }

    private static void MostrarTabela(IReadOnlyList<Usuario> usuarios)
    {
        Console.WriteLine($"{"Id",-4} {"Login",-20} {"Nome",-35}");
        Console.WriteLine(new string('-', 61));

        foreach (var usuario in usuarios)
        {
            Console.WriteLine($"{usuario.UsuarioId,-4} {usuario.Login,-20} {usuario.Nome,-35}");
        }
    }
}
