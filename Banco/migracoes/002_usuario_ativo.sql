-- Migração 002: remoção lógica de usuários.
-- Aplicada automaticamente por "dotnet run -- criar-banco" quando o banco
-- existente está na versão 1.
ALTER TABLE Usuario ADD COLUMN Ativo INTEGER NOT NULL DEFAULT 1 CHECK (Ativo IN (0, 1));

PRAGMA user_version = 2;
