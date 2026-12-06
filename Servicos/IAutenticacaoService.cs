using ReservaSalas.Dominio;

namespace ReservaSalas.Servicos;

//Contrato de login; permite trocar SQLite por Supabase Auth sem mexer nas telas
public interface IAutenticacaoService
{
    Usuario? Entrar(string login, string senha);
}
