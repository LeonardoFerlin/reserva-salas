using Microsoft.Data.Sqlite;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Cria o banco a partir de Banco/script.sql e aplica migrações incrementais.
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
                AplicarMigracoes();
                return;
            }

            ApagarArquivosDoBanco();
            Console.WriteLine("Banco antigo apagado.");
        }

        Criar();
    }

    private static void Criar()
    {
        var script = File.ReadAllText(Caminhos.ArquivoScript);

        using var con = new SqliteConnection(Conexao.CriarParaEscrita(Caminhos.ArquivoBanco));
        con.Open();
        ExecutarSql(con, script);

        Console.WriteLine($"Banco criado em: {Caminhos.ArquivoBanco}");
        Console.WriteLine($"Versão do schema: {LerVersao(con)}");
        Console.WriteLine("Usuários de teste: ana / 123456  e  bruno / senha123");
    }

    /// <summary>
    /// Equivalente ao onUpgrade: aplica os scripts de Banco/migracoes em ordem,
    /// sem apagar tabelas nem perder dados.
    /// </summary>
    private static void AplicarMigracoes()
    {
        using var con = new SqliteConnection(Conexao.Criar(Caminhos.ArquivoBanco));
        con.Open();

        var versao = LerVersao(con);

        // Bancos criados antes do versionamento têm user_version = 0.
        if (versao == 0 && TabelaExiste(con, "Usuario"))
        {
            versao = 1;
            DefinirVersao(con, versao);
            Console.WriteLine("Banco existente reconhecido como versão 1.");
        }

        if (!Directory.Exists(Caminhos.PastaMigracoes))
        {
            Console.WriteLine($"Banco na versão {versao}; nenhuma migração encontrada.");
            return;
        }

        var arquivos = Directory
            .GetFiles(Caminhos.PastaMigracoes, "*.sql")
            .OrderBy(arquivo => arquivo, StringComparer.OrdinalIgnoreCase);

        foreach (var arquivo in arquivos)
        {
            var nome = Path.GetFileName(arquivo);
            var prefixo = nome.Split('_')[0];

            if (!int.TryParse(prefixo, out var numero) || numero <= versao)
            {
                continue;
            }

            // Idempotência: se a coluna já existe, apenas avança a versão.
            if (numero == 2 && ColunaExiste(con, "Usuario", "Ativo"))
            {
                DefinirVersao(con, numero);
                versao = numero;
                Console.WriteLine($"Migração {nome} já estava aplicada.");
                continue;
            }

            ExecutarSql(con, File.ReadAllText(arquivo));
            versao = LerVersao(con);
            Console.WriteLine($"Migração {nome} aplicada.");
        }

        Console.WriteLine($"Banco na versão {versao}.");
    }

    private static void ExecutarSql(SqliteConnection con, string sql)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static long LerVersao(SqliteConnection con)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = "PRAGMA user_version;";
        return (long)cmd.ExecuteScalar()!;
    }

    private static void DefinirVersao(SqliteConnection con, long versao)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = $"PRAGMA user_version = {versao};";
        cmd.ExecuteNonQuery();
    }

    private static bool TabelaExiste(SqliteConnection con, string tabela)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $nome;";
        cmd.Parameters.AddWithValue("$nome", tabela);
        return (long)cmd.ExecuteScalar()! > 0;
    }

    private static bool ColunaExiste(SqliteConnection con, string tabela, string coluna)
    {
        using var cmd = con.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({tabela});";

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), coluna, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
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
