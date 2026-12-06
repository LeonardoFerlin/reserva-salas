using ReservaSalas.Dominio;
using ReservaSalas.Servicos;

namespace ReservaSalas.Interface;

//Estado compartilhado entre as telas; notifica quando uma escrita exige recarregar a lista
public class AppState
{
    private readonly PreferenciasService _preferenciasService;

    public AppState(PreferenciasService preferenciasService)
    {
        _preferenciasService = preferenciasService;
        Preferencias = preferenciasService.Carregar();
    }

    public Preferencias Preferencias { get; }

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
