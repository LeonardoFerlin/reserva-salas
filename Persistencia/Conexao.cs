using Microsoft.Data.Sqlite;

namespace ReservaSalas.Persistencia;

//Connection strings do SQLite; o modo normal exige que o arquivo já exista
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

    //Usado apenas pelo bootstrap, que pode criar o arquivo.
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
