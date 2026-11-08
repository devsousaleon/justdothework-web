-- Extensão utilizada pela versão Web. Não altera registros existentes ou o código do desktop.
-- Executar manualmente no banco configurado, antes de iniciar esta versão da API.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.Atividade', 'UltimoDesenvolvedorId') IS NULL
    ALTER TABLE dbo.Atividade ADD UltimoDesenvolvedorId int NULL;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Atividade_UltimoDesenvolvedor' AND parent_object_id = OBJECT_ID('dbo.Atividade'))
    EXEC('ALTER TABLE dbo.Atividade WITH CHECK ADD CONSTRAINT FK_Atividade_UltimoDesenvolvedor FOREIGN KEY (UltimoDesenvolvedorId) REFERENCES dbo.Usuario(Id)');
COMMIT TRANSACTION;
