using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ReservaSalas.Nuvem;

//Cliente HTTP do Supabase: timeout, retry em falhas transitórias, JWT e leitura de 0/1 registro
public sealed class SupabaseHttp : IDisposable
{
    private static readonly JsonSerializerOptions JsonOpcoes = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _client;
    private readonly SupabaseOpcoes _opcoes;

    public SupabaseHttp(SupabaseOpcoes opcoes)
    {
        _opcoes = opcoes;
        _client = new HttpClient
        {
            BaseAddress = new Uri(opcoes.Url.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(opcoes.TimeoutSegundos)
        };
    }

    public string? AccessToken { get; set; }

    // As interfaces do domínio são síncronas; a Task é aguardada aqui para não propagar async às telas.
    public JsonElement Enviar(
        HttpMethod metodo,
        string caminho,
        object? corpo = null,
        string? prefer = null,
        bool usarToken = true)
    {
        return EnviarAsync(metodo, caminho, corpo, prefer, usarToken)
            .GetAwaiter()
            .GetResult();
    }

    public async Task<JsonElement> EnviarAsync(
        HttpMethod metodo,
        string caminho,
        object? corpo = null,
        string? prefer = null,
        bool usarToken = true,
        CancellationToken cancellationToken = default)
    {
        Exception? ultimaFalha = null;

        // Só timeout, 429 e 5xx são repetidos; erros de negócio sobem na primeira resposta.
        for (var tentativa = 1; tentativa <= _opcoes.Tentativas; tentativa++)
        {
            try
            {
                using var request = new HttpRequestMessage(metodo, caminho);

                request.Headers.TryAddWithoutValidation("apikey", _opcoes.AnonKey);
                request.Headers.Accept.ParseAdd("application/json");

                if (usarToken && !string.IsNullOrWhiteSpace(AccessToken))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
                }

                if (!string.IsNullOrWhiteSpace(prefer))
                {
                    request.Headers.TryAddWithoutValidation("Prefer", prefer);
                }

                if (corpo is not null)
                {
                    request.Content = JsonContent.Create(corpo);
                }

                using var resposta = await _client.SendAsync(request, cancellationToken);
                var texto = await resposta.Content.ReadAsStringAsync(cancellationToken);

                if (!resposta.IsSuccessStatusCode)
                {
                    if (Transitoria(resposta.StatusCode) && tentativa < _opcoes.Tentativas)
                    {
                        await EsperarAsync(tentativa, cancellationToken);
                        continue;
                    }

                    throw CriarExcecao(resposta.StatusCode, texto, Transitoria(resposta.StatusCode));
                }

                if (string.IsNullOrWhiteSpace(texto))
                {
                    return default;
                }

                using var documento = JsonDocument.Parse(texto);
                return documento.RootElement.Clone();
            }
            catch (SupabaseException)
            {
                throw;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
            {
                ultimaFalha = ex;

                if (tentativa < _opcoes.Tentativas)
                {
                    await EsperarAsync(tentativa, cancellationToken);
                    continue;
                }
            }
        }

        throw new SupabaseException(
            "Falha de rede ao falar com o Supabase. Verifique a internet e tente novamente.",
            null,
            ultimaFalha,
            transitoria: true);
    }

    // Equivalente ao maybeSingle do PostgREST: 0 ou 1 registro, nunca uma lista.
    public JsonElement? ObterUm(JsonElement elemento)
    {
        if (elemento.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return null;
        }

        if (elemento.ValueKind != JsonValueKind.Array)
        {
            return elemento;
        }

        return elemento.GetArrayLength() switch
        {
            0 => null,
            1 => elemento[0].Clone(),
            _ => throw new SupabaseException("Mais de um registro retornado onde era esperado no máximo um.")
        };
    }

    public static T? Desserializar<T>(JsonElement elemento)
    {
        if (elemento.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(elemento.GetRawText(), JsonOpcoes);
    }

    public static List<T> DesserializarLista<T>(JsonElement elemento)
    {
        if (elemento.ValueKind != JsonValueKind.Array)
        {
            return new List<T>();
        }

        return JsonSerializer.Deserialize<List<T>>(elemento.GetRawText(), JsonOpcoes) ?? new List<T>();
    }

    public static string Codificar(string valor) => Uri.EscapeDataString(valor);

    public static void ValidarUuid(string valor, string campo)
    {
        if (!Guid.TryParse(valor, out _))
        {
            throw new ArgumentException($"{campo} inválido: esperado um UUID.");
        }
    }

    public string EnviarArquivo(string caminho, string arquivo, string contentType)
    {
        if (!File.Exists(arquivo))
        {
            throw new ArgumentException($"Arquivo não encontrado: {arquivo}");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, caminho);
        request.Headers.TryAddWithoutValidation("apikey", _opcoes.AnonKey);
        request.Headers.TryAddWithoutValidation("x-upsert", "true");

        if (!string.IsNullOrWhiteSpace(AccessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        }

        using var conteudo = new ByteArrayContent(File.ReadAllBytes(arquivo));
        conteudo.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        request.Content = conteudo;

        using var resposta = _client.Send(request);
        var texto = resposta.Content.ReadAsStringAsync().GetAwaiter().GetResult();

        if (!resposta.IsSuccessStatusCode)
        {
            throw CriarExcecao(resposta.StatusCode, texto);
        }

        return texto;
    }

    public void Dispose() => _client.Dispose();

    private static bool Transitoria(HttpStatusCode status) =>
        status is HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    private static Task EsperarAsync(int tentativa, CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromMilliseconds(200 * Math.Pow(2, tentativa - 1)), cancellationToken);

    private static SupabaseException CriarExcecao(
        HttpStatusCode status,
        string texto,
        bool transitoria = false)
    {
        var mensagem = ExtrairMensagem(texto) ?? status switch
        {
            HttpStatusCode.Unauthorized => "Sessão expirada ou credenciais inválidas.",
            HttpStatusCode.Forbidden => "Acesso negado pelo RLS do Supabase.",
            HttpStatusCode.Conflict => "Conflito de dados (por exemplo, horário já ocupado).",
            HttpStatusCode.TooManyRequests => "Muitas requisições. Tente novamente em instantes.",
            _ => $"Erro HTTP {(int)status} ao acessar o Supabase."
        };

        return new SupabaseException(mensagem, status, transitoria: transitoria);
    }

    private static string? ExtrairMensagem(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        try
        {
            using var documento = JsonDocument.Parse(texto);
            var raiz = documento.RootElement;

            if (raiz.ValueKind == JsonValueKind.Object)
            {
                foreach (var propriedade in new[] { "message", "error_description", "error", "details", "hint" })
                {
                    if (raiz.TryGetProperty(propriedade, out var valor)
                        && valor.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(valor.GetString()))
                    {
                        return valor.GetString();
                    }
                }
            }

            return texto.Length <= 300 ? texto : texto[..300];
        }
        catch (JsonException)
        {
            return texto.Length <= 300 ? texto : texto[..300];
        }
    }
}
