namespace ReservaSalas.Dominio;

/// <summary>
/// Preferências locais do aplicativo. São persistidas em JSON no perfil do
/// usuário do Windows (equivalente ao SharedPreferences do Flutter).
/// </summary>
public sealed class Preferencias
{
    public bool OnboardingConcluido { get; set; }

    public string? UltimoLogin { get; set; }

    public string FormatoData { get; set; } = "dd/MM/yyyy HH:mm";

    public int ItensPorPagina { get; set; } = 10;

    public HashSet<long> SalasFavoritas { get; set; } = new();

    public static Preferencias Padrao() => new();
}
