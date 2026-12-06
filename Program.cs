using System.Text;
using ReservaSalas.Interface;
using ReservaSalas.Persistencia;
using ReservaSalas.Servicos;

Console.OutputEncoding = Encoding.UTF8;

// Comando de manutenção: cria o banco a partir de Banco/script.sql.
if (args.Length > 0 && args[0].Equals("criar-banco", StringComparison.OrdinalIgnoreCase))
{
    DbBootstrap.Executar(recriar: args.Contains("--recriar"));
    return;
}

// A aplicação nunca cria o banco sozinha (RN10).
if (!File.Exists(Caminhos.ArquivoBanco))
{
    Console.WriteLine("Banco de dados não encontrado.");
    Console.WriteLine($"Esperado em: {Caminhos.ArquivoBanco}");
    Console.WriteLine("Crie com: dotnet run -- criar-banco");
    return;
}

// Composição: um único lugar onde as dependências são montadas.
var conexao = Conexao.Criar(Caminhos.ArquivoBanco);

var salas = new SalaSqlite(conexao);
var reservas = new ReservaSqlite(conexao);
var usuarios = new UsuarioSqlite(conexao);

var autenticacao = new AutenticacaoService(usuarios);
var reservaService = new ReservaService(reservas, salas);
var usuarioService = new UsuarioService(usuarios, reservas);
var sessao = new Sessao();
var menuUsuarios = new MenuUsuarios(usuarioService, sessao);

new Menu(autenticacao, reservaService, salas, reservas, sessao, menuUsuarios).Executar();
