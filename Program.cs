using System.Text;
using ReservaSalas.Interface;
using ReservaSalas.Nuvem;
using ReservaSalas.Persistencia;
using ReservaSalas.Servicos;

Console.OutputEncoding = Encoding.UTF8;

// Diagnóstico de configuração: valida URL/chave sem abrir conexão.
if (args.Contains("--validar-config", StringComparer.OrdinalIgnoreCase))
{
    try
    {
        var opcoes = SupabaseOpcoes.Carregar();
        Console.WriteLine($"Configuração válida para {opcoes.Url} (timeout {opcoes.TimeoutSegundos}s, {opcoes.Tentativas} tentativa(s)).");
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"Atenção: {ex.Message}");
    }

    return;
}

// Comando de manutenção: cria o banco a partir de Banco/script.sql.
if (args.Length > 0 && args[0].Equals("criar-banco", StringComparison.OrdinalIgnoreCase))
{
    DbBootstrap.Executar(recriar: args.Contains("--recriar"));
    return;
}

// Raiz de composição: escolhe SQLite ou Supabase sem mudar as telas.
var modo = args.Contains("--nuvem", StringComparer.OrdinalIgnoreCase)
    ? "nuvem"
    : SupabaseOpcoes.Modo();

ISalaRepositorio salas;
IReservaRepositorio reservas;
IUsuarioRepositorio usuarios;
IAutenticacaoService autenticacao;

if (modo == "nuvem")
{
    SupabaseOpcoes opcoes;

    try
    {
        opcoes = SupabaseOpcoes.Carregar();
    }
    catch (InvalidOperationException ex)
    {
        Console.WriteLine($"Atenção: {ex.Message}");
        return;
    }

    var http = new SupabaseHttp(opcoes);
    var auth = new SupabaseAuth(http);
    var usuariosNuvem = new SupabaseUsuarioRepositorio(http, auth);

    salas = new SalaSupabase(http);
    reservas = new ReservaSupabase(http);
    usuarios = usuariosNuvem;
    autenticacao = new SupabaseAutenticacaoService(auth, usuariosNuvem);

    Console.WriteLine($"Modo nuvem: {opcoes.Url}");
}
else
{
    // A aplicação nunca cria o banco sozinha (RN10).
    if (!File.Exists(Caminhos.ArquivoBanco))
    {
        Console.WriteLine("Banco de dados não encontrado.");
        Console.WriteLine($"Esperado em: {Caminhos.ArquivoBanco}");
        Console.WriteLine("Crie com: dotnet run -- criar-banco");
        return;
    }

    var conexao = Conexao.Criar(Caminhos.ArquivoBanco);

    salas = new SalaSqlite(conexao);
    reservas = new ReservaSqlite(conexao);
    usuarios = new UsuarioSqlite(conexao);
    autenticacao = new AutenticacaoService(usuarios);
}

var reservaService = new ReservaService(reservas, salas);
var usuarioService = new UsuarioService(usuarios, reservas);
var preferenciasService = new PreferenciasService(Caminhos.ArquivoPreferencias);
var estado = new AppState(preferenciasService);
var sessao = new Sessao();
var menuUsuarios = new MenuUsuarios(usuarioService, sessao, estado);

new Menu(autenticacao, reservaService, salas, reservas, sessao, menuUsuarios, estado).Executar();
