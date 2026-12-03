# Reserva de Salas de Reunião

Aplicação **console** em C# (.NET 11) para reserva de salas de reunião, usando **SQLite** via **ADO.NET** (`Microsoft.Data.Sqlite`).

Projeto da disciplina de Programação Orientada a Objetos: modelagem com `record`, separação entre domínio, persistência, serviços e interface, encapsulamento, validações, consultas parametrizadas e mapeamento linha → objeto.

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

## Stack

- .NET 11 / C# 13
- SQLite com tabelas `STRICT`
- `Microsoft.Data.Sqlite` 11.0.0
- SHA-256 (`System.Security.Cryptography`) para o hash da senha

## Como rodar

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

O arquivo gerado é `Banco/reservas.db` (ignorado pelo Git). O programa descobre a raiz do projeto a partir do executável, então funciona tanto com `dotnet run` quanto chamando o `.exe` em `bin/`.

## Usuários de teste

| Login | Senha | Nome |
|---|---|---|
| `ana` | `123456` | Ana Souza |
| `bruno` | `senha123` | Bruno Lima |

## Estrutura

```
├── Program.cs                 ponto de entrada e composição das dependências
├── Banco/
│   ├── script.sql             schema + dados de exemplo
│   └── reservas.db            gerado pelo bootstrap (não versionado)
├── Dominio/                   entidades (records) e enum, sem SQL
│   ├── Usuario.cs
│   ├── Sala.cs
│   ├── Reserva.cs
│   └── StatusReserva.cs
├── Persistencia/              ADO.NET e SQL
│   ├── Caminhos.cs
│   ├── Conexao.cs
│   ├── DbBootstrap.cs
│   ├── I*Repositorio.cs       contratos (abstração)
│   └── *Sqlite.cs             implementações com ExecuteReader/Scalar/NonQuery
├── Servicos/                  regras de negócio e hash de senha
│   ├── SenhaHelper.cs
│   ├── AutenticacaoService.cs
│   └── ReservaService.cs
└── Interface/                 telas de console
    ├── Sessao.cs
    └── Menu.cs
```

## Decisões técnicas

- **IDs** são `long`, alinhados ao `INTEGER PRIMARY KEY` do SQLite (RN01).
- **Dinheiro** é `decimal` no C# e `long` em centavos no banco (RN02).
- **Datas** são `TEXT` ISO 8601 (`yyyy-MM-dd HH:mm:ss`), o que permite comparar horários no próprio SQL (RN03).
- **Conflito de horário** é resolvido por um único `INSERT ... SELECT ... WHERE NOT EXISTS ... RETURNING`, atômico, sem janela entre a verificação e a inserção (RN05).
- **Consultas parametrizadas** (`$param` + `AddWithValue`) em todas as operações (RN09).
- **Banco não é criado silenciosamente**: `Mode = ReadWrite` na aplicação e `--criar-banco` explícito para o bootstrap (RN10).
- **Senha** nunca é gravada em texto puro; SHA-256 sem salt atende ao exercício, mas não seria adequado em produção.

## Roteiro de testes

- [ ] Login com senha correta e incorreta
- [ ] Listar salas (a sala inativa "Fênix" não aparece)
- [ ] Listar horários da Sala Aurora (mostra "Ocupado" e "Sua reserva")
- [ ] Reservar horário livre
- [ ] Reservar horário sobreposto (deve recusar)
- [ ] Reservar com horário no passado (deve recusar)
- [ ] Reservar com participantes acima da capacidade (deve recusar)
- [ ] Confirmar a própria reserva pendente
- [ ] Tentar confirmar reserva de outro usuário (deve falhar)
- [ ] Cancelar reserva pendente
- [ ] Sair e entrar com outro usuário
