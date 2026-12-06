namespace ReservaSalas.Dominio;

//Preferências locais, gravadas em JSON na pasta do usuário
public sealed class Preferencias
{
    public bool OnboardingConcluido { get; set; }

    public string? UltimoLogin { get; set; }

    public string FormatoData { get; set; } = "dd/MM/yyyy HH:mm";

    public int ItensPorPagina { get; set; } = 10;

    public HashSet<long> SalasFavoritas { get; set; } = new();

    public static Preferencias Padrao() => new();
}
