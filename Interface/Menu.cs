using System.Globalization;
using Microsoft.Data.Sqlite;
using ReservaSalas.Dominio;
using ReservaSalas.Persistencia;
using ReservaSalas.Servicos;

namespace ReservaSalas.Interface;

/// <summary>
/// Telas do sistema: login, menu principal e operações.
/// Toda entrada é lida com TryParse e as exceções de negócio são convertidas
/// em mensagens, para o programa não fechar quando o usuário digita errado.
/// </summary>
public class Menu
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    private static readonly string[] FormatosData =
    {
        "dd/MM/yyyy HH:mm",
        "dd/MM/yyyy",
        "yyyy-MM-dd HH:mm"
    };

    private readonly AutenticacaoService _autenticacao;
    private readonly ReservaService _reservaService;
    private readonly ISalaRepositorio _salas;
    private readonly IReservaRepositorio _reservas;
    private readonly Sessao _sessao;
    private readonly MenuUsuarios _menuUsuarios;

    private bool _executando = true;

    public Menu(
        AutenticacaoService autenticacao,
        ReservaService reservaService,
        ISalaRepositorio salas,
        IReservaRepositorio reservas,
        Sessao sessao,
        MenuUsuarios menuUsuarios)
    {
        _autenticacao = autenticacao;
        _reservaService = reservaService;
        _salas = salas;
        _reservas = reservas;
        _sessao = sessao;
        _menuUsuarios = menuUsuarios;
    }

    private Usuario UsuarioAtual =>
        _sessao.UsuarioAtual ?? throw new InvalidOperationException("Nenhum usuário autenticado.");

    public void Executar()
    {
        while (_executando)
        {
            try
            {
                if (_sessao.Autenticado)
                {
                    MenuPrincipal();
                }
                else
                {
                    FazerLogin();
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or SqliteException)
            {
                Console.WriteLine();
                Console.WriteLine($"Atenção: {ex.Message}");
                Pausar();
            }
        }
    }

    private void FazerLogin()
    {
        Console.WriteLine();
        Console.WriteLine("=== Reserva de Salas de Reunião ===");
        Console.Write("Login (0 para encerrar): ");
        var login = Console.ReadLine();

        // Entrada encerrada (EOF): não há mais nada a ler, então finaliza.
        if (login is null)
        {
            _executando = false;
            return;
        }

        if (login.Trim() == "0")
        {
            _executando = false;
            Console.WriteLine("Programa encerrado.");
            return;
        }

        Console.Write("Senha: ");
        var senha = LerSenha();

        var usuario = _autenticacao.Entrar(login, senha);

        if (usuario is null)
        {
            Console.WriteLine("Login ou senha inválidos.");
            return;
        }

        _sessao.Entrar(usuario);
        Console.WriteLine($"Bem-vindo(a), {usuario.Nome}!");
    }

    private void MenuPrincipal()
    {
        Console.WriteLine();
        Console.WriteLine($"=== Menu principal — {UsuarioAtual.Nome} ===");
        Console.WriteLine("1 - Listar salas");
        Console.WriteLine("2 - Listar horários de uma sala");
        Console.WriteLine("3 - Reservar sala");
        Console.WriteLine("4 - Confirmar reserva pendente");
        Console.WriteLine("5 - Cancelar reserva pendente");
        Console.WriteLine("6 - Gerenciar clientes");
        Console.WriteLine("7 - Sair (voltar ao login)");
        Console.Write("Opção: ");

        var opcao = Console.ReadLine();

        if (opcao is null)
        {
            _executando = false;
            return;
        }

        switch (opcao)
        {
            case "1":
                ListarSalas();
                break;
            case "2":
                ListarHorarios();
                break;
            case "3":
                Reservar();
                break;
            case "4":
                ConfirmarReserva();
                break;
            case "5":
                CancelarReserva();
                break;
            case "6":
                _menuUsuarios.Executar();
                break;
            case "7":
                Sair();
                break;
            default:
                throw new ArgumentException("Opção inválida.");
        }
    }

    private void ListarSalas()
    {
        var salas = _salas.ListarAtivas();

        Console.WriteLine();
        Console.WriteLine("--- Salas ativas ---");

        if (salas.Count == 0)
        {
            Console.WriteLine("Nenhuma sala ativa cadastrada.");
            Pausar();
            return;
        }

        Console.WriteLine($"{"Id",-4} {"Nome",-15} {"Cap.",5} {"Localização",-24} {"Valor/hora",12}");
        Console.WriteLine(new string('-', 66));

        foreach (var sala in salas)
        {
            var valorHora = sala.ValorHora.ToString("C", Cultura);
            Console.WriteLine($"{sala.SalaId,-4} {sala.Nome,-15} {sala.Capacidade,5} {sala.Localizacao,-24} {valorHora,12}");
        }

        Pausar();
    }

    private void ListarHorarios()
    {
        var salaId = LerLong("ID da sala: ");
        var sala = _salas.BuscarPorId(salaId)
            ?? throw new ArgumentException("Sala não encontrada.");

        if (!sala.Ativa)
        {
            throw new ArgumentException("Esta sala está inativa.");
        }

        var reservas = _reservas.ListarPorSala(salaId);

        Console.WriteLine();
        Console.WriteLine($"--- Horários da {sala.Nome} (capacidade {sala.Capacidade}) ---");

        if (reservas.Count == 0)
        {
            Console.WriteLine("Nenhuma reserva para esta sala.");
            Pausar();
            return;
        }

        Console.WriteLine($"{"Id",-4} {"Início",-16} {"Fim",-16} {"Status",-10} Situação");
        Console.WriteLine(new string('-', 62));

        foreach (var reserva in reservas)
        {
            var situacao = reserva.UsuarioId == UsuarioAtual.UsuarioId ? "Sua reserva" : "Ocupado";
            Console.WriteLine(
                $"{reserva.ReservaId,-4} {reserva.Inicio:dd/MM/yyyy HH:mm} {reserva.Fim:dd/MM/yyyy HH:mm} {reserva.Status,-10} {situacao}");
        }

        Pausar();
    }

    private void Reservar()
    {
        Console.WriteLine();
        Console.WriteLine("--- Nova reserva ---");

        var salaId = LerLong("ID da sala: ");
        var inicio = LerDataHora("Início (dd/MM/aaaa HH:mm): ");
        var fim = LerDataHora("Fim (dd/MM/aaaa HH:mm): ");
        var participantes = LerInteiro("Participantes: ");

        var reservaId = _reservaService.Reservar(
            UsuarioAtual.UsuarioId, salaId, inicio, fim, participantes);

        Console.WriteLine();
        Console.WriteLine($"Reserva {reservaId} criada com status PENDENTE.");
        Console.WriteLine("Use a opção 4 do menu para confirmá-la.");
        Pausar();
    }

    private void ConfirmarReserva()
    {
        var pendentes = _reservas.ListarPendentesDoUsuario(UsuarioAtual.UsuarioId);

        Console.WriteLine();
        Console.WriteLine("--- Minhas reservas pendentes ---");

        if (pendentes.Count == 0)
        {
            Console.WriteLine("Você não tem reservas pendentes.");
            Pausar();
            return;
        }

        MostrarReservas(pendentes);

        var reservaId = LerLong("ID da reserva a confirmar: ");
        var confirmou = _reservaService.Confirmar(reservaId, UsuarioAtual.UsuarioId);

        if (!confirmou)
        {
            throw new InvalidOperationException(
                "Não foi possível confirmar: a reserva não existe, não é sua ou já foi confirmada.");
        }

        Console.WriteLine($"Reserva {reservaId} CONFIRMADA.");
        Pausar();
    }

    private void CancelarReserva()
    {
        var pendentes = _reservas.ListarPendentesDoUsuario(UsuarioAtual.UsuarioId);

        Console.WriteLine();
        Console.WriteLine("--- Minhas reservas pendentes ---");

        if (pendentes.Count == 0)
        {
            Console.WriteLine("Você não tem reservas pendentes para cancelar.");
            Pausar();
            return;
        }

        MostrarReservas(pendentes);

        var reservaId = LerLong("ID da reserva a cancelar: ");
        var cancelou = _reservaService.Cancelar(reservaId, UsuarioAtual.UsuarioId);

        if (!cancelou)
        {
            throw new InvalidOperationException(
                "Não foi possível cancelar: a reserva não existe, não é sua ou já foi confirmada.");
        }

        Console.WriteLine($"Reserva {reservaId} cancelada.");
        Pausar();
    }

    private void Sair()
    {
        var nome = UsuarioAtual.Nome;
        _sessao.Encerrar();
        Console.WriteLine($"Sessão encerrada. Até logo, {nome}!");
    }

    private void MostrarReservas(List<Reserva> reservas)
    {
        Console.WriteLine($"{"Id",-4} {"Sala",5} {"Início",-16} {"Fim",-16} {"Pessoas",7} {"Status",-10}");
        Console.WriteLine(new string('-', 64));

        foreach (var reserva in reservas)
        {
            Console.WriteLine(
                $"{reserva.ReservaId,-4} {reserva.SalaId,5} {reserva.Inicio:dd/MM/yyyy HH:mm} {reserva.Fim:dd/MM/yyyy HH:mm} {reserva.Participantes,7} {reserva.Status,-10}");
        }
    }

    private static long LerLong(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (!long.TryParse(texto, out var valor))
        {
            throw new ArgumentException("Número inválido.");
        }

        return valor;
    }

    private static int LerInteiro(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (!int.TryParse(texto, out var valor))
        {
            throw new ArgumentException("Número inválido.");
        }

        return valor;
    }

    private static DateTime LerDataHora(string rotulo)
    {
        Console.Write(rotulo);
        var texto = Console.ReadLine();

        if (!DateTime.TryParseExact(texto, FormatosData, Cultura, DateTimeStyles.None, out var data))
        {
            throw new ArgumentException(
                "Data/hora inválida. Use dd/MM/aaaa HH:mm (ex.: 20/12/2026 14:00).");
        }

        return data;
    }

    private static string LerSenha()
    {
        // Quando a entrada vem de um arquivo/pipe (testes automatizados),
        // não há console interativo para ler tecla por tecla.
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? string.Empty;
        }

        var senha = string.Empty;

        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);

            if (tecla.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return senha;
            }

            if (tecla.Key == ConsoleKey.Backspace)
            {
                if (senha.Length > 0)
                {
                    senha = senha[..^1];
                    Console.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(tecla.KeyChar))
            {
                senha += tecla.KeyChar;
                Console.Write('*');
            }
        }
    }

    private static void Pausar()
    {
        // Em execução não interativa (pipe), não bloqueia esperando Enter.
        if (Console.IsInputRedirected)
        {
            return;
        }

        Console.WriteLine();
        Console.Write("Pressione Enter para continuar...");
        Console.ReadLine();
    }
}
