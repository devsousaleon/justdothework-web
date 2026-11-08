-- 19/10/2026 - A fila normal é compartilhada; devoluções do QA ficam com o desenvolvedor anterior.
-- Atualização aditiva para a Web. Não altera os CREATE TABLE ou o código do desktop.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.Atividade', 'RetornoExclusivo') IS NULL
    ALTER TABLE dbo.Atividade ADD RetornoExclusivo bit NOT NULL CONSTRAINT DF_Atividade_RetornoExclusivo DEFAULT (0);
COMMIT TRANSACTION;
