# Reserva de Salas de Reunião

Aplicação **console** em C# (.NET 11) para reserva de salas de reunião, com dois
backends intercambiáveis: **SQLite** (padrão, local) e **Supabase** (Postgres +
Auth + Storage + RLS).

Projeto da disciplina de Programação Orientada a Objetos: modelagem com
`record`, separação entre domínio, persistência, serviços e interface,
encapsulamento, validações, consultas parametrizadas, mapeamento linha → objeto
e integração HTTP com a nuvem.

## Requisitos atendidos

| Código | Requisito |
|---|---|
| RF01 | Autenticar usuário (login/senha, mensagem de erro genérica) |
| RF02 | Listar salas ativas, ordenadas por nome, valor em reais |
| RF03 | Listar horários de uma sala, mostrando "Sua reserva" ou "Ocupado" |
| RF04 | Reservar sala (início < fim, sem passado, participantes ≤ capacidade, sem sobreposição) |
| RF05 | Confirmar reserva pendente do próprio usuário |
| RF06 | Encerrar sessão e voltar ao login |
| RF07 | Cancelar reserva pendente do próprio usuário (opcional) |
| RF08 | CRUD de clientes: cadastrar, listar, editar e remover (remoção lógica) |
| RF09 | Busca textual e filtros de salas/reservas sem acentos e sem caixa |
| RF10 | Preferências persistidas (formato de data, itens por página, favoritas) |

## Stack

- .NET 11 / C# 13
- SQLite com tabelas `STRICT` e migrações versionadas por `PRAGMA user_version`
- `Microsoft.Data.Sqlite` 11.0.0
- SHA-256 (`System.Security.Cryptography`) para o hash da senha no modo local
- Supabase (PostgREST + Auth + Storage) via `HttpClient`, sem SDK adicional

## Como rodar (modo local)

```bash
# 1. cria o banco a partir de Banco/script.sql (executa uma única vez)
dotnet run -- criar-banco

# 2. inicia a aplicação
dotnet run
```

Para apagar e recriar o banco do zero:

```bash
dotnet run -- criar-banco --recriar
```

O arquivo gerado é `Banco/reservas.db` (ignorado pelo Git). O programa descobre
a raiz do projeto a partir do executável, então funciona tanto com `dotnet run`
quanto chamando o `.exe` em `bin/`. Bancos antigos são migrados automaticamente
(`Banco/migracoes/`), sem apagar dados.

## Como rodar (modo nuvem / Supabase)

1. Crie um projeto no [Supabase](https://supabase.com).
2. Em **Authentication > Users**, crie os usuários com e-mail sintético
   (`ana@reserva.local`, `bruno@reserva.local`, …) e senha.
3. No **SQL Editor**, execute `Banco/supabase/schema.sql`. O trecho final cria
   os `profiles` dos usuários que já existem no Auth (login = prefixo do
   e-mail; `ana` vira ADMIN).
4. Copie `.env.example` para `.env` e preencha `SUPABASE_URL` e
   `SUPABASE_ANON_KEY` (Project Settings > API). O `.env` está no `.gitignore`.
5. Rode:

```bash
dotnet run -- --validar-config   # confere URL/chave e timeout sem conectar
dotnet run -- --nuvem            # ou defina RESERVA_MODO=nuvem no .env
```

A raiz de composição (`Program.cs`) escolhe entre `SalaSqlite`/`ReservaSqlite`/
`UsuarioSqlite` e `SalaSupabase`/`ReservaSupabase`/`SupabaseUsuarioRepositorio`.
As telas (`Menu`, `MenuUsuarios`) não conhecem SQL nem HTTP: só enxergam as
interfaces de `Persistencia/` e `IAutenticacaoService`.

> **Segurança:** use somente a chave **anon/public**. A chave `service_role`
> ignora o RLS e é recusada na inicialização. Nunca comite o `.env`.

### Modelagem e RLS no Supabase

| Tabela | Papel | Políticas principais |
|---|---|---|
| `profiles` | dados públicos do usuário, ligado a `auth.users` por `auth_id uuid` | `SELECT`/`UPDATE` do próprio perfil ou ADMIN; `INSERT`/`DELETE` só ADMIN |
| `salas` | catálogo compartilhado | leitura para autenticados |
| `reservas` | reservas com `tstzrange` + constraint de exclusão (`GiST`) contra sobreposição | dono ou ADMIN; `INSERT` exige `usuario_id = auth.uid()` mapeado |

As policies usam `USING` para **quais linhas podem ser lidas/alteradas** e
`WITH CHECK` para **o que pode ser gravado** (por exemplo, ninguém altera o
`usuario_id` de uma reserva para outra pessoa). As funções
`usuario_atual_id()` e `eh_admin()` são `security definer` para evitar recursão
nas policies de `profiles`.

O bucket privado `comprovantes` usa policies de Storage que permitem ao usuário
acessar apenas a pasta cujo primeiro segmento é o próprio `auth.uid()`.

> A policy de `UPDATE` de `profiles` não restringe colunas: hoje um usuário
> autenticado pode alterar o próprio `perfil`. Para produção, restrinja por
> trigger ou por `grant` de colunas.

### Tratamento de falhas na nuvem

- **Timeout** de 10 s configurável (`SUPABASE_TIMEOUT`).
- **Retry** com backoff exponencial para timeout, 429, 500, 502, 503 e 504
  (`SUPABASE_TENTATIVAS`, padrão 3).
- **Validação de UUID** em ids vindos do Auth, evitando montar consultas com
  valores fora do formato esperado.
- **`maybeSingle()`** implementado em `SupabaseHttp.ObterUm`: aceita 0 ou 1
  registro e falha explicitamente se a API devolver mais de um.
- **DTO ≠ entidade**: `Nuvem/Dtos.cs` usa `snake_case`/`timestamptz`/`uuid`;
  o domínio continua com `long`, `DateTime` e `decimal`.
- **Formulário aberto em erro de rede**: `Menu.Reservar` mantém os dados e
  oferece nova tentativa quando a falha é transitória.
- **Recarga reativa**: `AppState.NotificarAtualizacao()` dispara o evento
  `Atualizado` e o painel é recarregado após cada escrita.
- **Duplo envio**: `ReservaService` recusa o mesmo pedido repetido em 5 s; no
  Postgres a constraint de exclusão é a barreira final.

## Usuários de teste (modo local)

| Login | Senha | Nome |
|---|---|---|
| `ana` | `123456` | Ana Souza |
| `bruno` | `senha123` | Bruno Lima |

## Estrutura

```
├── Program.cs                 raiz de composição (SQLite ou Supabase)
├── Banco/
│   ├── script.sql             schema + dados de exemplo (versão 2)
│   ├── migracoes/             migrações incrementais (002_usuario_ativo.sql)
│   ├── supabase/schema.sql    schema Postgres + RLS + Storage + seed
│   └── reservas.db            gerado pelo bootstrap (não versionado)
├── Dominio/                   entidades (records) e enums, sem SQL/HTTP
│   ├── Usuario.cs, Sala.cs, Reserva.cs, StatusReserva.cs
│   ├── ConsultaReservas.cs    filtros imutáveis de reservas
│   └── Preferencias.cs
├── Persistencia/              ADO.NET e SQL (modo local)
│   ├── Caminhos.cs, Conexao.cs, DbBootstrap.cs
│   ├── I*Repositorio.cs       contratos (abstração)
│   └── *Sqlite.cs             ExecuteReader/Scalar/NonQuery
├── Servicos/                  regras de negócio
│   ├── SenhaHelper.cs, AutenticacaoService.cs
│   ├── ReservaService.cs, UsuarioService.cs, PreferenciasService.cs
│   ├── IAutenticacaoService.cs
│   └── FiltroTexto.cs, FiltroSalas.cs, FiltroReservas.cs
├── Nuvem/                     integração Supabase
│   ├── SupabaseOpcoes.cs      configuração segura + .env
│   ├── SupabaseHttp.cs        timeout, retry, JWT, UUID, maybeSingle
│   ├── SupabaseAuth.cs        login/cadastro com e-mail sintético
│   ├── Dtos.cs                DTOs snake_case separados do domínio
│   ├── *Supabase.cs           repositórios (salas, reservas, usuários)
│   ├── SupabaseStorage.cs     upload de comprovantes
│   └── SupabaseException.cs
└── Interface/                 telas de console
    ├── Sessao.cs, Menu.cs, MenuUsuarios.cs
    ├── AppState.cs, Estilo.cs, EntradaConsole.cs
```

## Decisões técnicas

- **IDs** são `long`, alinhados ao `INTEGER PRIMARY KEY` do SQLite e ao
  `bigint identity` do Postgres (RN01). O Supabase Auth usa `uuid` em
  `profiles.auth_id`, sem contaminar o domínio.
- **Dinheiro** é `decimal` no C# e `long` em centavos no banco (RN02).
- **Datas** são `TEXT` ISO 8601 (`yyyy-MM-dd HH:mm:ss`) no SQLite e
  `timestamptz` no Postgres (RN03).
- **Conflito de horário** no SQLite é resolvido por um único
  `INSERT ... SELECT ... WHERE NOT EXISTS ... RETURNING`, atômico (RN05); no
  Supabase, por `EXCLUDE USING gist (sala_id WITH =, tstzrange(inicio, fim)
  WITH &&)`.
- **Consultas parametrizadas** (`$param` + `AddWithValue`) em todas as
  operações locais (RN09).
- **Banco não é criado silenciosamente**: `Mode = ReadWrite` na aplicação e
  `--criar-banco` explícito para o bootstrap (RN10).
- **Senha** nunca é gravada em texto puro no modo local; no modo nuvem quem
  guarda a senha é o Supabase Auth. SHA-256 sem salt atende ao exercício, mas
  não seria adequado em produção.
- **Remoção lógica de cliente** (`Ativo = false`) preserva reservas e histórico
  e bloqueia novos logins, com `UPDATE ... WHERE NOT EXISTS (reserva)` atômico.
- **Preferências** ficam em `%AppData%\ReservaSalas\preferencias.json` e são
  carregadas por `AppState`.

## Itens da rubrica original de Flutter adaptados para console

| Item | Situação |
|---|---|
| Splash / onboarding | Tela de abertura e onboarding na primeira execução (`Menu.MostrarSplash`/`ExecutarOnboarding`) |
| Navegação e rotas | Menu numerado com telas de salas, reservas, detalhes, clientes e preferências |
| Formulários e estado | `EntradaConsole` com leitura tolerante + `AppState` com evento de atualização |
| Carregamento paralelo | `Task.WaitAll` no painel (salas + reservas) |
| Hero / imagens / slivers | **N/A**: console não renderiza imagens nem listas com scroll gráfico |
| `url_launcher` | **N/A**: não há links externos no fluxo |
| Debounce visual | **N/A**: entrada é bloqueante; a prevenção de duplo envio cobre o caso |

## Roteiro de testes

- [X] Login com senha correta e incorreta
- [X] Listar salas (a sala inativa "Fênix" não aparece)
- [X] Filtrar salas por capacidade, nome/local e valor máximo
- [X] Listar horários da Sala Aurora (mostra "Ocupado" e "Sua reserva")
- [X] Reservar horário livre
- [X] Reservar horário sobreposto (deve recusar)
- [X] Reservar com horário no passado (deve recusar)
- [X] Reservar com participantes acima da capacidade (deve recusar)
- [X] Confirmar a própria reserva pendente
- [X] Tentar confirmar reserva de outro usuário (deve falhar)
- [X] Cancelar reserva pendente
- [X] "Minhas reservas" com filtro de texto, status, sala e período
- [X] Favoritar sala e alterar formato de data/itens por página
- [X] Cadastrar, editar, listar e remover cliente (remoção lógica)
- [X] Sair e entrar com outro usuário
- [ ] Migrar um banco versão 1 para a versão 2 sem perder dados
- [ ] `--validar-config` recusa chave `service_role`
- [ ] (Com projeto Supabase) login, listagem e reserva em modo nuvem
