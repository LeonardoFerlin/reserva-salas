using System.Globalization;
using Microsoft.Data.Sqlite;
using ReservaSalas.Dominio;
using ReservaSalas.Nuvem;
using ReservaSalas.Persistencia;
using ReservaSalas.Servicos;

namespace ReservaSalas.Interface;

/// <summary>
/// Telas do sistema: splash, onboarding, login, menu principal, reservas,
/// filtros e preferências. Toda entrada é lida com TryParse e as exceções de
/// negócio são convertidas em mensagens, para o programa não fechar quando o
/// usuário digita errado.
/// </summary>
public class Menu
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("pt-BR");

    private readonly IAutenticacaoService _autenticacao;
    private readonly ReservaService _reservaService;
    private readonly ISalaRepositorio _salas;
    private readonly IReservaRepositorio _reservas;
    private readonly Sessao _sessao;
    private readonly MenuUsuarios _menuUsuarios;
    private readonly AppState _estado;

    private bool _executando = true;

    public Menu(
        IAutenticacaoService autenticacao,
        ReservaService reservaService,
        ISalaRepositorio salas,
        IReservaRepositorio reservas,
        Sessao sessao,
        MenuUsuarios menuUsuarios,
        AppState estado)
    {
        _autenticacao = autenticacao;
        _reservaService = reservaService;
        _salas = salas;
        _reservas = reservas;
        _sessao = sessao;
        _menuUsuarios = menuUsuarios;
        _estado = estado;
    }

    private Usuario UsuarioAtual =>
        _sessao.UsuarioAtual ?? throw new InvalidOperationException("Nenhum usuário autenticado.");

    public void Executar()
    {
        MostrarSplash();
        ExecutarOnboarding();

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
                EntradaConsole.Pausar();
            }
        }
    }

    private static void MostrarSplash()
    {
        Console.WriteLine();
        Estilo.Titulo("RESERVA DE SALAS DE REUNIÃO");
        Console.WriteLine("  Console • .NET 11 • SQLite • Supabase (opcional)");
        Estilo.Separador(48);
    }

    private void ExecutarOnboarding()
    {
        if (_estado.Preferencias.OnboardingConcluido)
        {
            return;
        }

        Estilo.Secao("Bem-vindo(a)");
        Console.WriteLine("1. Entre com login e senha (ana / 123456 para testar).");
        Console.WriteLine("2. Consulte salas, detalhes e horários.");
        Console.WriteLine("3. Reserve, confirme e cancele as suas reservas.");
        Console.WriteLine("4. Use os filtros e as preferências para personalizar a navegação.");
        Console.WriteLine();

        _estado.Preferencias.OnboardingConcluido = true;
        _estado.SalvarPreferencias();

        EntradaConsole.Pausar();
    }

    private void FazerLogin()
    {
        Estilo.Titulo("Reserva de Salas de Reunião");

        var sugestao = _estado.Preferencias.UltimoLogin;
        Console.Write(sugestao is null
            ? "Login (0 para encerrar): "
            : $"Login [{sugestao}] (0 para encerrar): ");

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

        if (string.IsNullOrWhiteSpace(login) && sugestao is not null)
        {
            login = sugestao;
        }

        var senha = EntradaConsole.LerSenha();
        var usuario = _autenticacao.Entrar(login, senha);

        if (usuario is null)
        {
            Console.WriteLine("Login ou senha inválidos.");
            return;
        }

        _sessao.Entrar(usuario);

        _estado.Preferencias.UltimoLogin = usuario.Login;
        _estado.SalvarPreferencias();
        _estado.NotificarAtualizacao();

        Estilo.Sucesso($"Bem-vindo(a), {usuario.Nome}!");
    }

    private void MenuPrincipal()
    {
        Estilo.Titulo($"Menu principal — {UsuarioAtual.Nome}");
        MostrarPainel();

        Console.WriteLine("1 - Listar salas (com filtros)");
        Console.WriteLine("2 - Detalhar uma sala");
        Console.WriteLine("3 - Listar horários de uma sala");
        Console.WriteLine("4 - Reservar sala");
        Console.WriteLine("5 - Minhas reservas (com filtros)");
        Console.WriteLine("6 - Confirmar reserva pendente");
        Console.WriteLine("7 - Cancelar reserva pendente");
        Console.WriteLine("8 - Gerenciar clientes");
        Console.WriteLine("9 - Preferências");
        Console.WriteLine("0 - Sair (voltar ao login)");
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
                DetalharSala();
                break;
            case "3":
                ListarHorarios();
                break;
            case "4":
                Reservar();
                break;
            case "5":
                MinhasReservas();
                break;
            case "6":
                ConfirmarReserva();
                break;
            case "7":
                CancelarReserva();
                break;
            case "8":
                _menuUsuarios.Executar();
                break;
            case "9":
                PreferenciasTela();
                break;
            case "0":
                Sair();
                break;
            default:
                throw new ArgumentException("Opção inválida.");
        }
    }

    /// <summary>
    /// Carrega salas e reservas em paralelo. É o equivalente console ao
    /// carregamento paralelo/FutureBuilder da abertura de tela.
    /// </summary>
    private void MostrarPainel()
    {
        Estilo.Carregando("Carregando painel...");

        try
        {
            var salasTask = Task.Run(() => _salas.ListarAtivas().Count);
            var reservasTask = Task.Run(() => _reservas.ListarDoUsuario(UsuarioAtual.UsuarioId).Count);

            Task.WaitAll(salasTask, reservasTask);

            Console.WriteLine(
                $"Salas ativas: {salasTask.Result} | Suas reservas: {reservasTask.Result} | Estado v{_estado.Versao}");
        }
        catch (AggregateException)
        {
            Console.WriteLine("Painel indisponível no momento.");
        }
    }

    private void ListarSalas()
    {
        Estilo.Secao("Salas ativas");

        var capacidade = EntradaConsole.LerInteiroOpcional("Capacidade mínima (Enter = todas): ");
        var local = EntradaConsole.LerTextoOpcional("Localização ou nome (Enter = todos): ");
        var valor = EntradaConsole.LerDecimalOpcional("Valor máximo por hora (Enter = sem limite): ");

        Estilo.Carregando("Consultando salas...");
        var salas = FiltroSalas.Filtrar(_salas.ListarAtivas(), capacidade, local, valor);

        if (salas.Count == 0)
        {
            Estilo.Aviso("Nenhuma sala encontrada com esses filtros.");
            EntradaConsole.Pausar();
            return;
        }

        Console.WriteLine($"{"Id",-4} {"Nome",-15} {"Cap.",5} {"Localização",-24} {"Valor/hora",12} Fav.");
        Estilo.Separador(68);

        foreach (var sala in salas)
        {
            var valorHora = sala.ValorHora.ToString("C", Cultura);
            var favorita = _estado.EhFavorita(sala.SalaId) ? "*" : string.Empty;
            Console.WriteLine(
                $"{sala.SalaId,-4} {sala.Nome,-15} {sala.Capacidade,5} {sala.Localizacao,-24} {valorHora,12} {favorita,4}");
        }

        Console.WriteLine();
        var detalhe = EntradaConsole.LerLongOpcional("Detalhar sala por Id (Enter para voltar): ");

        if (detalhe is not null)
        {
            DetalharSala(detalhe.Value);
        }
        else
        {
            EntradaConsole.Pausar();
        }
    }

    private void DetalharSala()
    {
        var salaId = EntradaConsole.LerLong("ID da sala: ");
        DetalharSala(salaId);
    }

    private void DetalharSala(long salaId)
    {
        var sala = _salas.BuscarPorId(salaId)
            ?? throw new ArgumentException("Sala não encontrada.");

        Estilo.Secao($"Sala {sala.Nome}{(_estado.EhFavorita(salaId) ? " *" : string.Empty)}");
        Console.WriteLine($"Id:           {sala.SalaId}");
        Console.WriteLine($"Capacidade:   {sala.Capacidade} pessoa(s)");
        Console.WriteLine($"Localização:  {sala.Localizacao}");
        Console.WriteLine($"Valor/hora:   {sala.ValorHora.ToString("C", Cultura)}");
        Console.WriteLine($"Situação:     {(sala.Ativa ? "Ativa" : "Inativa")}");

        Estilo.Carregando("Consultando reservas...");
        var reservas = _reservas.ListarPorSala(salaId);

        Estilo.Secao("Reservas desta sala");

        if (reservas.Count == 0)
        {
            Console.WriteLine("Nenhuma reserva para esta sala.");
        }
        else
        {
            MostrarReservas(
                reservas,
                new Dictionary<long, string> { [sala.SalaId] = sala.Nome },
                UsuarioAtual.UsuarioId);
        }

        if (EntradaConsole.Confirmar("Alternar esta sala como favorita?", padrao: false))
        {
            _estado.AlternarFavorita(salaId);
            Console.WriteLine(_estado.EhFavorita(salaId)
                ? "Sala adicionada aos favoritos."
                : "Sala removida dos favoritos.");
        }

        EntradaConsole.Pausar();
    }

    private void ListarHorarios()
    {
        var salaId = EntradaConsole.LerLong("ID da sala: ");
        var sala = _salas.BuscarPorId(salaId)
            ?? throw new ArgumentException("Sala não encontrada.");

        if (!sala.Ativa)
        {
            throw new ArgumentException("Esta sala está inativa.");
        }

        Estilo.Carregando("Consultando horários...");
        var reservas = _reservas.ListarPorSala(salaId);

        Estilo.Secao($"Horários da {sala.Nome} (capacidade {sala.Capacidade})");

        if (reservas.Count == 0)
        {
            Console.WriteLine("Nenhuma reserva para esta sala.");
            EntradaConsole.Pausar();
            return;
        }

        MostrarReservas(
            reservas,
            new Dictionary<long, string> { [sala.SalaId] = sala.Nome },
            UsuarioAtual.UsuarioId);

        EntradaConsole.Pausar();
    }

    private void Reservar()
    {
        Estilo.Secao("Nova reserva");

        var salaId = EntradaConsole.LerLong("ID da sala: ");
        var sala = _salas.BuscarPorId(salaId)
            ?? throw new ArgumentException("Sala não encontrada.");

        // Campo dependente: a capacidade da sala escolhida orienta o formulário.
        Console.WriteLine($"Sala {sala.Nome} — capacidade máxima: {sala.Capacidade} participante(s).");

        var inicio = EntradaConsole.LerDataHora("Início (dd/MM/aaaa HH:mm): ");
        var fim = EntradaConsole.LerDataHora("Fim (dd/MM/aaaa HH:mm): ");
        var participantes = EntradaConsole.LerInteiro("Participantes: ");

        long reservaId;

        while (true)
        {
            try
            {
                reservaId = _reservaService.Reservar(
                    UsuarioAtual.UsuarioId, salaId, inicio, fim, participantes);
                break;
            }
            catch (InvalidOperationException ex)
                when (ex.InnerException is HttpRequestException or TaskCanceledException
                    || ex is SupabaseException { Transitoria: true })
            {
                // Mantém o formulário aberto: os dados digitados continuam válidos.
                Estilo.Aviso("Sem conexão com a nuvem. Os dados da reserva foram mantidos.");
                if (!EntradaConsole.Confirmar("Tentar enviar novamente?", padrao: true))
                {
                    return;
                }
            }
        }

        _estado.NotificarAtualizacao();

        Console.WriteLine();
        Estilo.Sucesso($"Reserva {reservaId} criada com status PENDENTE.");
        Console.WriteLine("Use a opção 6 do menu para confirmá-la.");
        EntradaConsole.Pausar();
    }

    private void MinhasReservas()
    {
        Estilo.Carregando("Consultando suas reservas...");
        var todas = _reservas.ListarDoUsuario(UsuarioAtual.UsuarioId);

        Estilo.Secao("Minhas reservas");

        if (todas.Count == 0)
        {
            Console.WriteLine("Você ainda não tem reservas.");
            EntradaConsole.Pausar();
            return;
        }

        var nomes = _salas.ListarTodas().ToDictionary(sala => sala.SalaId, sala => sala.Nome);
        var consulta = LerConsultaReservas(_estado.ConsultaAtual);
        _estado.ConsultaAtual = consulta;
        var filtradas = FiltroReservas.Filtrar(todas, consulta, nomes);

        if (filtradas.Count == 0)
        {
            Estilo.Aviso("Nenhuma reserva encontrada com esses filtros.");
            EntradaConsole.Pausar();
            return;
        }

        MostrarReservas(filtradas, nomes, UsuarioAtual.UsuarioId);
        Console.WriteLine();
        Console.WriteLine($"Total: {filtradas.Count} reserva(s).");

        var reservaId = EntradaConsole.LerLongOpcional("Detalhar reserva por Id (Enter para voltar): ");

        if (reservaId is not null)
        {
            DetalharReserva(reservaId.Value, todas, nomes);
        }
        else
        {
            EntradaConsole.Pausar();
        }
    }

    private ConsultaReservas LerConsultaReservas(ConsultaReservas atual)
    {
        Console.WriteLine();
        Console.WriteLine("Filtros (Enter mantém o valor atual; 0 limpa):");

        var texto = EntradaConsole.LerTextoComPadrao(
            $"Texto [{atual.Texto}] ('-' limpa): ",
            atual.Texto);

        if (texto == "-")
        {
            texto = string.Empty;
        }

        var statusTexto = EntradaConsole.LerTextoOpcional(
            $"Status [{(atual.Status is null ? "todos" : atual.Status.ToString())}] (0=todos, 1=PENDENTE, 2=CONFIRMADA): ");

        StatusReserva? status = statusTexto switch
        {
            null => atual.Status,
            "0" => null,
            "1" => StatusReserva.Pendente,
            "2" => StatusReserva.Confirmada,
            _ => throw new ArgumentException("Status inválido.")
        };

        var salaTexto = EntradaConsole.LerTextoOpcional(
            $"Id da sala [{atual.SalaId?.ToString() ?? "todas"}] (0=todas): ");

        long? salaId = salaTexto switch
        {
            null => atual.SalaId,
            "0" => null,
            _ => long.TryParse(salaTexto, out var id)
                ? id
                : throw new ArgumentException("Id de sala inválido.")
        };

        var de = EntradaConsole.LerDataHoraOuManter(
            $"De [{atual.De?.ToString("dd/MM/yyyy HH:mm") ?? "sem limite"}] (0 limpa): ",
            atual.De);

        var ate = EntradaConsole.LerDataHoraOuManter(
            $"Até [{atual.Ate?.ToString("dd/MM/yyyy HH:mm") ?? "sem limite"}] (0 limpa): ",
            atual.Ate);

        if (de is not null && ate is not null && de > ate)
        {
            throw new ArgumentException("A data inicial não pode ser maior que a final.");
        }

        return new ConsultaReservas(texto, status, salaId, de, ate);
    }

    private void DetalharReserva(
        long reservaId,
        IReadOnlyList<Reserva>? doUsuario,
        IReadOnlyDictionary<long, string> nomes)
    {
        var reserva = doUsuario?.FirstOrDefault(item => item.ReservaId == reservaId)
            ?? _reservas.BuscarPorId(reservaId);

        if (reserva is null || reserva.UsuarioId != UsuarioAtual.UsuarioId)
        {
            throw new ArgumentException("Reserva não encontrada.");
        }

        var nomeSala = nomes.TryGetValue(reserva.SalaId, out var nome)
            ? nome
            : reserva.SalaId.ToString();

        Estilo.Secao($"Reserva {reserva.ReservaId}");
        Console.WriteLine($"Sala:          {nomeSala} (Id {reserva.SalaId})");
        Console.WriteLine($"Início:        {reserva.Inicio:dd/MM/yyyy HH:mm}");
        Console.WriteLine($"Fim:           {reserva.Fim:dd/MM/yyyy HH:mm}");
        Console.WriteLine($"Participantes: {reserva.Participantes}");
        Console.WriteLine($"Status:        {reserva.Status}");
        Console.WriteLine($"Criada em:     {reserva.CriadaEm:dd/MM/yyyy HH:mm}");

        EntradaConsole.Pausar();
    }

    private void ConfirmarReserva()
    {
        var pendentes = _reservas.ListarPendentesDoUsuario(UsuarioAtual.UsuarioId);
        var nomes = _salas.ListarTodas().ToDictionary(sala => sala.SalaId, sala => sala.Nome);

        Estilo.Secao("Minhas reservas pendentes");

        if (pendentes.Count == 0)
        {
            Console.WriteLine("Você não tem reservas pendentes.");
            EntradaConsole.Pausar();
            return;
        }

        MostrarReservas(pendentes, nomes, UsuarioAtual.UsuarioId);

        var reservaId = EntradaConsole.LerLong("ID da reserva a confirmar: ");
        var confirmou = _reservaService.Confirmar(reservaId, UsuarioAtual.UsuarioId);

        if (!confirmou)
        {
            throw new InvalidOperationException(
                "Não foi possível confirmar: a reserva não existe, não é sua ou já foi confirmada.");
        }

        _estado.NotificarAtualizacao();
        Estilo.Sucesso($"Reserva {reservaId} CONFIRMADA.");
        EntradaConsole.Pausar();
    }

    private void CancelarReserva()
    {
        var pendentes = _reservas.ListarPendentesDoUsuario(UsuarioAtual.UsuarioId);
        var nomes = _salas.ListarTodas().ToDictionary(sala => sala.SalaId, sala => sala.Nome);

        Estilo.Secao("Minhas reservas pendentes");

        if (pendentes.Count == 0)
        {
            Console.WriteLine("Você não tem reservas pendentes para cancelar.");
            EntradaConsole.Pausar();
            return;
        }

        MostrarReservas(pendentes, nomes, UsuarioAtual.UsuarioId);

        var reservaId = EntradaConsole.LerLong("ID da reserva a cancelar: ");
        var cancelou = _reservaService.Cancelar(reservaId, UsuarioAtual.UsuarioId);

        if (!cancelou)
        {
            throw new InvalidOperationException(
                "Não foi possível cancelar: a reserva não existe, não é sua ou já foi confirmada.");
        }

        _estado.NotificarAtualizacao();
        Estilo.Sucesso($"Reserva {reservaId} cancelada.");
        EntradaConsole.Pausar();
    }

    private void PreferenciasTela()
    {
        while (true)
        {
            Estilo.Secao("Preferências");
            Console.WriteLine($"1 - Formato de data: {_estado.Preferencias.FormatoData}");
            Console.WriteLine($"2 - Itens por página: {_estado.Preferencias.ItensPorPagina}");
            Console.WriteLine($"3 - Salas favoritas: {DescreverFavoritas()}");
            Console.WriteLine("4 - Restaurar padrões");
            Console.WriteLine("0 - Voltar");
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
                        AlterarFormatoData();
                        break;
                    case "2":
                        AlterarItensPorPagina();
                        break;
                    case "3":
                        AlterarFavoritas();
                        break;
                    case "4":
                        RestaurarPreferencias();
                        break;
                    default:
                        throw new ArgumentException("Opção inválida.");
                }
            }
            catch (ArgumentException ex)
            {
                Estilo.Aviso($"Atenção: {ex.Message}");
                EntradaConsole.Pausar();
            }
        }
    }

    private string DescreverFavoritas()
    {
        if (_estado.Preferencias.SalasFavoritas.Count == 0)
        {
            return "nenhuma";
        }

        var nomes = _salas.ListarTodas()
            .Where(sala => _estado.Preferencias.SalasFavoritas.Contains(sala.SalaId))
            .Select(sala => sala.Nome);

        return string.Join(", ", nomes);
    }

    private void AlterarFormatoData()
    {
        Console.WriteLine("1 - dd/MM/yyyy HH:mm");
        Console.WriteLine("2 - yyyy-MM-dd HH:mm");
        var opcao = EntradaConsole.LerTexto("Opção: ");

        _estado.Preferencias.FormatoData = opcao switch
        {
            "1" => "dd/MM/yyyy HH:mm",
            "2" => "yyyy-MM-dd HH:mm",
            _ => throw new ArgumentException("Opção inválida.")
        };

        _estado.SalvarPreferencias();
        Estilo.Sucesso("Formato de data atualizado.");
    }

    private void AlterarItensPorPagina()
    {
        var itens = EntradaConsole.LerInteiro("Itens por página (5 a 50): ");

        if (itens is < 5 or > 50)
        {
            throw new ArgumentException("Informe um valor entre 5 e 50.");
        }

        _estado.Preferencias.ItensPorPagina = itens;
        _estado.SalvarPreferencias();
        Estilo.Sucesso("Quantidade de itens atualizada.");
    }

    private void AlterarFavoritas()
    {
        var salas = _salas.ListarAtivas();

        foreach (var sala in salas)
        {
            var marca = _estado.EhFavorita(sala.SalaId) ? "*" : " ";
            Console.WriteLine($"{marca} {sala.SalaId,-4} {sala.Nome}");
        }

        var salaId = EntradaConsole.LerLongOpcional(
            "Id para favoritar/desfavoritar (Enter para voltar): ");

        if (salaId is null)
        {
            return;
        }

        if (salas.All(sala => sala.SalaId != salaId))
        {
            throw new ArgumentException("Sala não encontrada entre as ativas.");
        }

        _estado.AlternarFavorita(salaId.Value);
        Estilo.Sucesso(_estado.EhFavorita(salaId.Value)
            ? "Sala adicionada aos favoritos."
            : "Sala removida dos favoritos.");
    }

    private void RestaurarPreferencias()
    {
        if (!EntradaConsole.Confirmar("Restaurar as preferências padrão?", padrao: false))
        {
            return;
        }

        var login = _estado.Preferencias.UltimoLogin;

        _estado.Preferencias.OnboardingConcluido = true;
        _estado.Preferencias.UltimoLogin = login;
        _estado.Preferencias.FormatoData = "dd/MM/yyyy HH:mm";
        _estado.Preferencias.ItensPorPagina = 10;
        _estado.Preferencias.SalasFavoritas.Clear();
        _estado.SalvarPreferencias();

        Estilo.Sucesso("Preferências restauradas.");
    }

    private void Sair()
    {
        var nome = UsuarioAtual.Nome;
        _sessao.Encerrar();
        _estado.NotificarAtualizacao();
        Estilo.Sucesso($"Sessão encerrada. Até logo, {nome}!");
    }

    private static void MostrarReservas(
        IEnumerable<Reserva> reservas,
        IReadOnlyDictionary<long, string>? nomes = null,
        long? usuarioAtualId = null)
    {
        Console.WriteLine(
            $"{"Id",-4} {"Sala",-15} {"Início",-16} {"Fim",-16} {"Pes.",4} {"Status",-10} Situação");
        Estilo.Separador(82);

        foreach (var reserva in reservas)
        {
            var nomeSala = nomes is not null && nomes.TryGetValue(reserva.SalaId, out var nome)
                ? nome
                : reserva.SalaId.ToString();

            var situacao = usuarioAtualId is null
                ? string.Empty
                : reserva.UsuarioId == usuarioAtualId ? "Sua reserva" : "Ocupado";

            Console.WriteLine(
                $"{reserva.ReservaId,-4} {nomeSala,-15} {reserva.Inicio:dd/MM/yyyy HH:mm} {reserva.Fim:dd/MM/yyyy HH:mm} {reserva.Participantes,4} {reserva.Status,-10} {situacao}");
        }
    }
}
