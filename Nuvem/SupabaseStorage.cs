namespace ReservaSalas.Nuvem;

/// <summary>
/// Upload para o Supabase Storage. O bucket "comprovantes" é privado e as
/// policies deixam cada usuário acessar apenas a própria pasta.
/// </summary>
public sealed class SupabaseStorage
{
    private readonly SupabaseHttp _http;

    public SupabaseStorage(SupabaseHttp http)
    {
        _http = http;
    }

    /// <summary>
    /// Envia um arquivo para o bucket e devolve o caminho interno salvo.
    /// O chamador pode usar <paramref name="pasta"/> = auth.uid() para casar
    /// com a policy de Storage.
    /// </summary>
    public string Enviar(string bucket, string pasta, string nomeArquivo, string arquivoLocal)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bucket);
        ArgumentException.ThrowIfNullOrWhiteSpace(pasta);
        ArgumentException.ThrowIfNullOrWhiteSpace(nomeArquivo);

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
