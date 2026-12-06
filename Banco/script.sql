-- ============================================================
-- Reserva de Salas de Reunião — schema SQLite
-- Executado uma única vez por: dotnet run -- criar-banco
-- ============================================================

PRAGMA foreign_keys = ON;
PRAGMA journal_mode = WAL;

-- ------------------------------------------------------------
-- Usuario: quem se autentica. A senha é guardada como hash SHA-256.
-- ------------------------------------------------------------
CREATE TABLE Usuario (
    UsuarioId INTEGER PRIMARY KEY,
    Login     TEXT    NOT NULL UNIQUE,
    Nome      TEXT    NOT NULL,
    SenhaHash TEXT    NOT NULL,
    Ativo     INTEGER NOT NULL DEFAULT 1 CHECK (Ativo IN (0, 1))
) STRICT;

-- ------------------------------------------------------------
-- Sala: catálogo compartilhado. Valor em centavos (RN02).
-- Ativa = 0 esconde a sala das listagens (RF02).
-- ------------------------------------------------------------
CREATE TABLE Sala (
    SalaId            INTEGER PRIMARY KEY,
    Nome              TEXT    NOT NULL UNIQUE,
    Capacidade        INTEGER NOT NULL CHECK (Capacidade > 0),
    Localizacao       TEXT    NOT NULL,
    ValorHoraCentavos INTEGER NOT NULL CHECK (ValorHoraCentavos >= 0),
    Ativa             INTEGER NOT NULL DEFAULT 1 CHECK (Ativa IN (0, 1))
) STRICT;

-- ------------------------------------------------------------
-- Reserva: nasce PENDENTE e é confirmada pelo dono.
-- Datas em TEXT ISO 8601 (yyyy-MM-dd HH:mm:ss), comparáveis
-- lexicograficamente. Fim > Inicio é garantido pelo banco.
-- ------------------------------------------------------------
CREATE TABLE Reserva (
    ReservaId     INTEGER PRIMARY KEY,
    SalaId        INTEGER NOT NULL,
    UsuarioId     INTEGER NOT NULL,
    Inicio        TEXT    NOT NULL,
    Fim           TEXT    NOT NULL,
    Participantes INTEGER NOT NULL CHECK (Participantes > 0),
    Status        TEXT    NOT NULL CHECK (Status IN ('PENDENTE', 'CONFIRMADA')),
    CriadaEm      TEXT    NOT NULL,
    FOREIGN KEY (SalaId)    REFERENCES Sala (SalaId),
    FOREIGN KEY (UsuarioId) REFERENCES Usuario (UsuarioId),
    CHECK (Fim > Inicio)
) STRICT;

-- Acelera a consulta de conflito (SalaId + Inicio).
CREATE INDEX idx_reserva_sala_inicio ON Reserva (SalaId, Inicio);

-- ------------------------------------------------------------
-- Dados de exemplo
-- Senhas (SHA-256):
--   ana   -> 123456
--   bruno -> senha123
-- ------------------------------------------------------------
INSERT INTO Usuario (Login, Nome, SenhaHash) VALUES
    ('ana',   'Ana Souza',  '8D969EEF6ECAD3C29A3A629280E686CF0C3F5D5A86AFF3CA12020C923ADC6C92'),
    ('bruno', 'Bruno Lima', '55A5E9E78207B4DF8699D60886FA070079463547B095D1A05BC719BB4E6CD251');

INSERT INTO Sala (Nome, Capacidade, Localizacao, ValorHoraCentavos, Ativa) VALUES
    ('Sala Aurora',    4,  '1º andar - Ala Norte', 5000,  1),
    ('Sala Bosque',    8,  '1º andar - Ala Sul',   7500,  1),
    ('Sala Cristal',   12, '2º andar - Ala Norte', 9000,  1),
    ('Sala Diamante',  20, '3º andar - Auditório', 15000, 1),
    ('Sala Esmeralda', 6,  '2º andar - Ala Sul',   6500,  1),
    ('Sala Fênix',     10, 'Térreo - Em reforma',  5500,  0);

-- Reservas futuras para já existir conteúdo nas telas.
-- date('now', '+1 day') || ' HH:00:00' gera o formato ISO esperado.
INSERT INTO Reserva (SalaId, UsuarioId, Inicio, Fim, Participantes, Status, CriadaEm) VALUES
    (1, 2, date('now', '+1 day') || ' 09:00:00', date('now', '+1 day') || ' 10:00:00', 3, 'CONFIRMADA', datetime('now')),
    (1, 1, date('now', '+1 day') || ' 14:00:00', date('now', '+1 day') || ' 15:00:00', 2, 'PENDENTE',   datetime('now')),
    (2, 1, date('now', '+1 day') || ' 10:00:00', date('now', '+1 day') || ' 11:30:00', 6, 'PENDENTE',   datetime('now')),
    (3, 2, date('now', '+2 days') || ' 08:00:00', date('now', '+2 days') || ' 09:00:00', 4, 'CONFIRMADA', datetime('now'));

-- Versão do schema, usada pelo DbBootstrap para aplicar migrações futuras.
PRAGMA user_version = 2;
