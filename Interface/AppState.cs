using ReservaSalas.Dominio;
using ReservaSalas.Servicos;

namespace ReservaSalas.Interface;

/// <summary>
/// Estado compartilhado entre as telas. Equivale ao ChangeNotifier/Provider:
/// guarda as preferências e avisa quem estiver interessado quando algo muda.
/// O console não redesenha sozinho, então a notificação é usada para recarregar
/// painéis e listas depois de uma escrita.
/// </summary>
public class AppState
{
    private readonly PreferenciasService _preferenciasService;

    public AppState(PreferenciasService preferenciasService)
    {
        _preferenciasService = preferenciasService;
        Preferencias = preferenciasService.Carregar();
    }

    public Preferencias Preferencias { get; }

    /// <summary>Última consulta usada na tela de reservas (estado guardado).</summary>
    public ConsultaReservas ConsultaAtual { get; set; } = new();

    public int Versao { get; private set; }

    public event Action? Atualizado;

    public void SalvarPreferencias()
    {
        _preferenciasService.Salvar(Preferencias);
        NotificarAtualizacao();
    }

    public void AlternarFavorita(long salaId)
    {
        if (!Preferencias.SalasFavoritas.Add(salaId))
        {
            Preferencias.SalasFavoritas.Remove(salaId);
        }

        SalvarPreferencias();
    }

    public bool EhFavorita(long salaId) => Preferencias.SalasFavoritas.Contains(salaId);

    public void NotificarAtualizacao()
    {
        Versao++;
        Atualizado?.Invoke();
    }
}
