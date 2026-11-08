-- 19/10/2026 - Autoria e etapa histórica dos períodos iniciados pela versão Web.
-- Registros anteriores permanecem nulos: a autoria histórica não é inferida.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.Execucao', 'UsuarioId') IS NULL
    ALTER TABLE dbo.Execucao ADD UsuarioId int NULL;
IF COL_LENGTH('dbo.Execucao', 'Etapa') IS NULL
    ALTER TABLE dbo.Execucao ADD Etapa int NULL;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Execucao_Usuario' AND parent_object_id = OBJECT_ID('dbo.Execucao'))
    EXEC('ALTER TABLE dbo.Execucao WITH CHECK ADD CONSTRAINT FK_Execucao_Usuario FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuario(Id)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Execucao_Atividade_Etapa_DataFim' AND object_id = OBJECT_ID('dbo.Execucao'))
    EXEC('CREATE INDEX IX_Execucao_Atividade_Etapa_DataFim ON dbo.Execucao (AtividadeId, Etapa, DataFim) INCLUDE (UsuarioId)');
COMMIT TRANSACTION;
