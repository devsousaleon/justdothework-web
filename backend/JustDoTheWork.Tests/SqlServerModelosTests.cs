using System.Text.Json;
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

public sealed class SqlServerModelosTests
{
    [SqlServerIsoladoFact]
    public async Task ModeloPersisteDocxFiltraConcorreEImprimeNoSqlServerIsolado()
    {
        var diretorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (diretorio is not null && !File.Exists(Path.Combine(diretorio.FullName, "JustDoTheWork.Web.sln"))) diretorio = diretorio.Parent;
        Assert.NotNull(diretorio);
        using var config = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(diretorio.FullName, "backend", "JustDoTheWork.Api", "appsettings.Local.json")));
        var conexao = new SqlConnectionStringBuilder(config.RootElement.GetProperty("ConnectionStrings").GetProperty("JustDoTheWork").GetString());
        var nomeBanco = "JDW_WEB_TEST_" + Guid.NewGuid().ToString("N");
        var administracao = new SqlConnectionStringBuilder(conexao.ConnectionString) { InitialCatalog = "master" };
        conexao.InitialCatalog = nomeBanco;
        await using var master = new SqlConnection(administracao.ConnectionString); await master.OpenAsync();
        await using (var criar = new SqlCommand($"CREATE DATABASE [{nomeBanco}]", master)) await criar.ExecuteNonQueryAsync();
        try
        {
            var factory = new JustDoTheWorkDbContextFactory(conexao.ConnectionString, 15, 150);
            int usuarioId, tipoId, execucaoId;
            await using (var context = factory.CreateDbContext())
            {
                await context.Database.EnsureCreatedAsync();
                var perfil = new TipoUsuario { Tipo = FluxoAtividade.TechLead };
                context.TiposUsuario.Add(perfil); context.TiposModelo.Add(new TipoModelo { Descricao = "Outro" });
                await context.SaveChangesAsync();
                var tipo = new TipoModelo { Descricao = "Histórico Execução" };
                var usuario = new Usuario { Nome = "Emissor isolado", Logon = "lead", Senha = "hash-isolado", TipoUsuarioId = perfil.Id };
                var projeto = new Projeto { Nome = "Projeto isolado" };
                context.TiposModelo.Add(tipo); context.Usuarios.Add(usuario); context.Projetos.Add(projeto); await context.SaveChangesAsync();
                var atividade = new Atividade { Nome = "Atividade isolada", ProjetoId = projeto.Id };
                context.Atividades.Add(atividade); await context.SaveChangesAsync();
                var execucao = new Execucao { AtividadeId = atividade.Id, UsuarioId = usuario.Id, Etapa = EtapaAtividade.Historiador };
                context.Execucoes.Add(execucao); await context.SaveChangesAsync();
                usuarioId = usuario.Id; tipoId = tipo.Id; execucaoId = execucao.Id;
            }
            var ator = new UsuarioAtualTeste { Sessao = BancoTeste.Sessao(usuarioId, FluxoAtividade.TechLead) };
            var documentos = new DocumentoModeloService(new DocumentoDescricaoService());
            var modelos = new ModeloRelatorioService(new ModeloRelatorioRepository(factory, ator), documentos);
            var relatorios = new RelatorioExecucaoService(new RelatorioExecucaoRepository(factory, ator), documentos, new RelogioAplicacao(TimeProvider.System));
            var id = await modelos.IncluirAsync(new() { Descricao = "Modelo SQL isolado", TipoModeloId = tipoId, TextoHtml = "<h1>{{Projeto.Nome}}</h1><p>{{Execucao.Id}} {{Usuario.Nome}}</p>" });
            var original = await modelos.BuscarPorIdAsync(id);
            Assert.True(original.DocumentoValido); Assert.NotNull(original.Texto);
            Assert.Single((await modelos.PesquisarAsync(new() { Nome = "SQL", TipoModeloId = tipoId, Ativo = true })).Itens);
            Assert.Single(await relatorios.ModelosAsync());
            var impressao = await relatorios.PrepararAsync(new() { ExecucaoIds = [execucaoId], ModeloId = id });
            Assert.Contains("Projeto isolado", Assert.Single(impressao.Registros).Html);
            Assert.Contains("Emissor isolado", impressao.Registros[0].Html);
            await modelos.EditarAsync(id, new() { Descricao = "Alteração SQL", TipoModeloId = tipoId, Ativo = false, Texto = original.Texto, Revisao = original.Revisao });
            Assert.Single((await modelos.PesquisarAsync(new() { Ativo = false })).Itens); Assert.Empty(await relatorios.ModelosAsync());
            Assert.Equal(ErroNegocio.Conflito, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => modelos.ExcluirAsync(id, new() { Revisao = original.Revisao }))).Erro);
            await modelos.ExcluirAsync(id, new() { Revisao = (await modelos.BuscarPorIdAsync(id)).Revisao });
            Assert.Empty((await modelos.PesquisarAsync(new())).Itens);
        }
        finally
        {
            SqlConnection.ClearAllPools();
            Assert.Matches("^JDW_WEB_TEST_[0-9a-f]{32}$", nomeBanco);
            await using var remover = new SqlCommand($"ALTER DATABASE [{nomeBanco}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{nomeBanco}];", master) { CommandTimeout = 30 };
            await remover.ExecuteNonQueryAsync();
        }
    }
}
