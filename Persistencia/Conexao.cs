using Microsoft.Data.Sqlite;

namespace ReservaSalas.Persistencia;

/// <summary>
/// Monta a connection string do SQLite.
/// O modo ReadWrite (RN10) exige que o arquivo já exista: a aplicação nunca
/// cria o banco silenciosamente. A criação é feita uma única vez pelo DbBootstrap.
/// </summary>
public static class Conexao
{
    public static string Criar(string arquivo)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(arquivo),
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true,
            DefaultTimeout = 5
        };

        return builder.ToString();
    }

    /// <summary>
    /// Usada somente pelo bootstrap: ReadWriteCreate cria o arquivo se ele não existir.
    /// </summary>
    public static string CriarParaEscrita(string arquivo)
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(arquivo),
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            DefaultTimeout = 5
        };

        return builder.ToString();
    }
}
