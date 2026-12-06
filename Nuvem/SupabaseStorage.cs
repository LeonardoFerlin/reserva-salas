namespace ReservaSalas.Nuvem;

//Upload para o bucket privado de comprovantes
public sealed class SupabaseStorage
{
    private readonly SupabaseHttp _http;

    public SupabaseStorage(SupabaseHttp http)
    {
        _http = http;
    }

    public string Enviar(string bucket, string pasta, string nomeArquivo, string arquivoLocal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket);
        ArgumentException.ThrowIfNullOrWhiteSpace(pasta);
        ArgumentException.ThrowIfNullOrWhiteSpace(nomeArquivo);

        // O primeiro segmento da pasta precisa ser o auth.uid() para a policy do Storage.
        var caminho = $"{pasta.Trim('/')}/{nomeArquivo.Trim('/')}";
        var contentType = ContentType(arquivoLocal);

        _http.EnviarArquivo($"storage/v1/object/{bucket}/{caminho}", arquivoLocal, contentType);

        return caminho;
    }

    private static string ContentType(string arquivo)
    {
        return Path.GetExtension(arquivo).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".txt" => "text/plain",
            _ => "application/octet-stream"
        };
    }
}
