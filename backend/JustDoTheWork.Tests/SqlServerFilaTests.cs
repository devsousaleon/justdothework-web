using System.Text.Json;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using JustDoTheWork.Infrastructure.Documents;
using JustDoTheWork.Infrastructure.Persistence;
using JustDoTheWork.Infrastructure.Persistence.Repositories;
using JustDoTheWork.Infrastructure.Time;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class SqlServerFilaTests
{
    [SqlServerIsoladoFact]
    public async Task DoisDesenvolvedoresDisputamUmaPendenteESomenteUmAssumeNoSqlServer()
    {
        var diretorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (diretorio is not null && !File.Exists(Path.Combine(diretorio.FullName, "JustDoTheWork.Web.sln"))) diretorio = diretorio.Parent;
        Assert.NotNull(diretorio);
        using var config = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(diretorio.FullName, "backend", "JustDoTheWork.Api", "appsettings.Local.json")));
        var conexao = new SqlConnectionStringBuilder(config.RootElement.GetProperty("ConnectionStrings").GetProperty("JustDoTheWork").GetString());
        var nomeBanco = "JDW_WEB_TEST_" + Guid.NewGuid().ToString("N");
        var administracao = new SqlConnectionStringBuilder(conexao.ConnectionString) { InitialCatalog = "master" };
        conexao.InitialCatalog = nomeBanco;
        await using var master = new SqlConnection(administracao.ConnectionString);
        await master.OpenAsync();
        await using (var criar = new SqlCommand($"CREATE DATABASE [{nomeBanco}]", master) { CommandTimeout = 30 }) await criar.ExecuteNonQueryAsync();
        try
        {
            var factory = new JustDoTheWorkDbContextFactory(conexao.ConnectionString, 15, 150);
            int idAtividade, idPrimeiro, idSegundo;
            await using (var context = factory.CreateDbContext())
            {
                await context.Database.EnsureCreatedAsync();
                var perfil = new TipoUsuario { Tipo = FluxoAtividade.Desenvolvedor };
                var projeto = new Projeto { Nome = "Projeto isolado de concorrência" };
                context.TiposUsuario.Add(perfil);
                context.Projetos.Add(projeto);
                await context.SaveChangesAsync();
                var primeiro = new Usuario { Nome = "Primeiro dev", Logon = "dev1", TipoUsuarioId = perfil.Id, Senha = "hash-isolado" };
                var segundo = new Usuario { Nome = "Segundo dev", Logon = "dev2", TipoUsuarioId = perfil.Id, Senha = "hash-isolado" };
                context.Usuarios.AddRange(primeiro, segundo);
                await context.SaveChangesAsync();
                var atividade = new Atividade { Nome = "Disputa isolada", ProjetoId = projeto.Id, Status = StatusAtividade.Pendente, Etapa = EtapaAtividade.Desenvolvedor, UsuarioResponsavelId = primeiro.Id };
                context.Atividades.Add(atividade);
                await context.SaveChangesAsync();
                idAtividade = atividade.Id; idPrimeiro = primeiro.Id; idSegundo = segundo.Id;
            }
            AtividadeService Controller(int id)
            {
                var ator = new UsuarioAtualTeste { Sessao = BancoTeste.Sessao(id, FluxoAtividade.Desenvolvedor) };
                var repository = new AtividadeRepository(factory, ator);
                var documentos = new DocumentoDescricaoService();
                return new(repository, documentos, new MovimentacaoAtividadeService(repository, ator, new RelogioAplicacao(TimeProvider.System), documentos));
            }
            var primeiroController = Controller(idPrimeiro);
            var segundoController = Controller(idSegundo);
            var original = await primeiroController.BuscarPorIdAsync(idAtividade);
            var largada = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<Exception?> Tentar(AtividadeService controller)
            {
                await largada.Task;
                try
                {
                    await controller.AlterarStatusAsync(idAtividade, new() { StatusAtual = original.Status, EtapaAtual = original.Etapa, UsuarioResponsavelAtualId = original.UsuarioResponsavelId, Revisao = original.Revisao, NovoStatus = StatusAtividade.Executando });
                    return null;
                }
                catch (Exception erro) { return erro; }
            }
            var primeiraTentativa = Tentar(primeiroController);
            var segundaTentativa = Tentar(segundoController);
            largada.SetResult();
            var resultados = await Task.WhenAll(primeiraTentativa, segundaTentativa);
            Assert.Single(resultados, resultado => resultado is null);
            var rejeicao = Assert.IsType<ExcecaoNegocio>(Assert.Single(resultados, resultado => resultado is not null));
            Assert.Contains(rejeicao.Erro, new[] { ErroNegocio.Conflito, ErroNegocio.NaoEncontrado });
            await using var verificacao = factory.CreateDbContext();
            var salva = await verificacao.Atividades.SingleAsync();
            var periodo = Assert.Single(await verificacao.Execucoes.ToListAsync());
            Assert.Equal(StatusAtividade.Executando, salva.Status);
            Assert.Equal(salva.UsuarioResponsavelId, periodo.UsuarioId);
            Assert.Equal(EtapaAtividade.Desenvolvedor, periodo.Etapa);
            Assert.Null(periodo.DataFim);
        }
        finally
        {
            // Somente o banco temporário gerado por este teste pode ser removido.
            if (!nomeBanco.StartsWith("JDW_WEB_TEST_", StringComparison.Ordinal) || !Guid.TryParseExact(nomeBanco[13..], "N", out _)) throw new InvalidOperationException("Nome de banco temporário inesperado.");
            using var pool = new SqlConnection(conexao.ConnectionString);
            SqlConnection.ClearPool(pool);
            await using var remover = new SqlCommand($"ALTER DATABASE [{nomeBanco}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{nomeBanco}]", master) { CommandTimeout = 30 };
            await remover.ExecuteNonQueryAsync();
        }
    }
}

public sealed class SqlServerIsoladoFactAttribute : FactAttribute
{
    public SqlServerIsoladoFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("JDW_TESTAR_SQL_ISOLADO") != "1") Skip = "Defina JDW_TESTAR_SQL_ISOLADO=1 para testar concorrência em um banco temporário do SQL Server.";
    }
}
