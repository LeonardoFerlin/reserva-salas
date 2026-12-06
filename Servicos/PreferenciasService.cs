using System.Text.Encodings.Web;
using System.Text.Json;
using ReservaSalas.Dominio;

namespace ReservaSalas.Servicos;

/// <summary>
/// Lê e grava as preferências em JSON. A gravação é atômica (arquivo temporário
/// + substituição), para não deixar um JSON pela metade se o processo cair.
/// </summary>
public class PreferenciasService
{
    private static readonly JsonSerializerOptions Opcoes = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _arquivo;

    public PreferenciasService(string arquivo)
    {
        _arquivo = arquivo;
    }

    public Preferencias Carregar()
    {
        if (!File.Exists(_arquivo))
        {
            return Preferencias.Padrao();
        }

        try
        {
            var json = File.ReadAllText(_arquivo);
            return JsonSerializer.Deserialize<Preferencias>(json, Opcoes) ?? Preferencias.Padrao();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Preferências corrompidas não podem impedir o aplicativo de abrir.
            return Preferencias.Padrao();
        }
    }

    public void Salvar(Preferencias preferencias)
    {
        var pasta = Path.GetDirectoryName(_arquivo)!;
        Directory.CreateDirectory(pasta);

        var temporario = _arquivo + ".tmp";
        var json = JsonSerializer.Serialize(preferencias, Opcoes);

        File.WriteAllText(temporario, json);
        File.Move(temporario, _arquivo, overwrite: true);
    }
}
