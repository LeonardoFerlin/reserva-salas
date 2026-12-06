using System.Text.Encodings.Web;
using System.Text.Json;
using ReservaSalas.Dominio;

namespace ReservaSalas.Servicos;

//Le e grava as preferencias em JSON, com escrita atomica.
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
        // Arquivo corrompido ou inacessível não pode impedir o programa de abrir.
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return Preferencias.Padrao();
        }
    }

    public void Salvar(Preferencias preferencias)
    {
        var pasta = Path.GetDirectoryName(_arquivo)!;
        Directory.CreateDirectory(pasta);

        // Grava em .tmp e substitui; se o processo cair, o JSON antigo continua intacto.
        var temporario = _arquivo + ".tmp";
        var json = JsonSerializer.Serialize(preferencias, Opcoes);

        File.WriteAllText(temporario, json);
        File.Move(temporario, _arquivo, overwrite: true);
    }
}
