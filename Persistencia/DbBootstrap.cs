using Microsoft.Data.Sqlite;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Cria o banco a partir de Banco/script.sql.
/// Só executa quando o programa é chamado com o argumento "criar-banco",
/// respeitando a RN10 (o banco não é criado silenciosamente).
/// </summary>
public static class DbBootstrap
{
    public static void Executar(bool recriar)
    {
        if (File.Exists(Caminhos.ArquivoBanco))
        {
            if (!recriar)
            {
                Console.WriteLine($"O banco já existe: {Caminhos.ArquivoBanco}");
                Console.WriteLine("Use 'dotnet run -- criar-banco --recriar' para apagar e criar de novo.");
                return;
            }

            ApagarArquivosDoBanco();
            Console.WriteLine("Banco antigo apagado.");
        }

        var script = File.ReadAllText(Caminhos.ArquivoScript);

        using var con = new SqliteConnection(Conexao.CriarParaEscrita(Caminhos.ArquivoBanco));
        con.Open();

        using var cmd = con.CreateCommand();
        cmd.CommandText = script;
        cmd.ExecuteNonQuery();

        Console.WriteLine($"Banco criado em: {Caminhos.ArquivoBanco}");
        Console.WriteLine("Usuários de teste: ana / 123456  e  bruno / senha123");
    }

    private static void ApagarArquivosDoBanco()
    {
        // O SQLite pode manter os arquivos -wal e -shm ao lado do .db principal.
        foreach (var sufixo in new[] { string.Empty, "-wal", "-shm" })
        {
            var arquivo = Caminhos.ArquivoBanco + sufixo;

            if (File.Exists(arquivo))
            {
                File.Delete(arquivo);
            }
        }
    }
}
