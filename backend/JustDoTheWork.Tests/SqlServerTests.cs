using System.Text.Json;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using JustDoTheWork.Infrastructure.Documents;
using JustDoTheWork.Infrastructure.Persistence;
using JustDoTheWork.Infrastructure.Persistence.Repositories;
using JustDoTheWork.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class SqlServerTests
{
    [Fact]
    public void MappingsPreservamTabelasColunasTiposBinariosEConcorrenciaDoDesktop()
    {
        using var context = new JustDoTheWorkDbContext(new DbContextOptionsBuilder<JustDoTheWorkDbContext>()
            .UseSqlServer("Server=servidor-de-teste;Database=teste;Integrated Security=True;Encrypt=True").Options);
        Assert.Equal("Usuario", context.Model.FindEntityType(typeof(Usuario))!.GetTableName());
        var atividade = context.Model.FindEntityType(typeof(Atividade))!;
        Assert.Equal("varbinary(max)", atividade.FindProperty(nameof(Atividade.Descricao))!.GetColumnType());
        Assert.Equal("datetime", atividade.FindProperty(nameof(Atividade.DataCriacao))!.GetColumnType());
        Assert.True(atividade.FindProperty(nameof(Atividade.ProjetoId))!.IsNullable);
        foreach (var propriedade in new[] { nameof(Atividade.Status), nameof(Atividade.Etapa), nameof(Atividade.UsuarioResponsavelId) })
            Assert.True(atividade.FindProperty(propriedade)!.IsConcurrencyToken);
        Assert.Equal(2, (int)StatusAtividade.Pendente);
        Assert.Equal(6, (int)StatusAtividade.Finalizado);
    }

    [SqlServerLeituraFact]
    public async Task ConsultasReaisSomenteLeituraNosQuatroModulos()
    {
        var diretorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (diretorio is not null && !File.Exists(Path.Combine(diretorio.FullName, "JustDoTheWork.Web.sln"))) diretorio = diretorio.Parent;
        Assert.NotNull(diretorio);
        using var configuracao = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(diretorio.FullName, "backend", "JustDoTheWork.Api", "appsettings.Local.json")));
        var connectionString = configuracao.RootElement.GetProperty("ConnectionStrings").GetProperty("JustDoTheWork").GetString();
        var compatibility = configuracao.RootElement.GetProperty("SqlServer").GetProperty("CompatibilityLevel").GetInt32();
        var factory = new JustDoTheWorkDbContextFactory(connectionString, 10, compatibility);
        await using var context = await factory.CreateDbContextAsync();
        Assert.True(await context.Database.CanConnectAsync());
        var ator = new UsuarioAtualTeste { Sessao = BancoTeste.Sessao(1, FluxoAtividade.TechLead) };
        var usuarios = new UsuarioRepository(factory, ator);
        var projetos = new ProjetoRepository(factory, ator);
        var execucoes = new ExecucaoRepository(factory, ator);
        var atividades = new AtividadeRepository(factory, ator);
        var paginaUsuarios = await usuarios.PesquisarAsync(new() { Nome = "" });
        var paginaProjetos = await projetos.PesquisarAsync(new());
        var paginaAtividades = await atividades.PesquisarAsync(new());
        var paginaExecucoes = await execucoes.PesquisarAsync(new());
        var painel = await new PainelRepository(factory, ator).ObterAsync();
        Assert.Equal(await context.Atividades.CountAsync(a => a.Status == StatusAtividade.Pendente || a.Status == StatusAtividade.Executando || a.Status == StatusAtividade.Pausado), painel.Tarefas.Count);
        Assert.Equal(await context.Usuarios.CountAsync(), paginaUsuarios.Total);
        Assert.Equal(await context.Projetos.CountAsync(), paginaProjetos.Total);
        Assert.Equal(await context.Atividades.CountAsync(), paginaAtividades.Total);
        Assert.Equal(await context.Execucoes.CountAsync(), paginaExecucoes.Total);
        Assert.DoesNotContain("senha", JsonSerializer.Serialize(paginaUsuarios), StringComparison.OrdinalIgnoreCase);
        if (paginaUsuarios.Itens.Count > 0) Assert.NotNull(await usuarios.BuscarPorIdAsync(paginaUsuarios.Itens[0].Id));
        if (paginaProjetos.Itens.Count > 0) Assert.NotNull(await projetos.BuscarPorIdAsync(paginaProjetos.Itens[0].Id));
        if (paginaAtividades.Itens.Count > 0) Assert.NotNull(await atividades.BuscarPorIdAsync(paginaAtividades.Itens[0].Id));
        if (paginaExecucoes.Itens.Count > 0) Assert.NotNull(await execucoes.BuscarPorIdAsync(paginaExecucoes.Itens[0].Id));
        if (paginaExecucoes.Itens.FirstOrDefault() is { } periodo)
        {
            var projetoId = await context.Atividades.Where(a => a.Id == periodo.AtividadeId).Select(a => a.ProjetoId).SingleAsync();
            var filtrados = await execucoes.PesquisarAsync(new() { ProjetoId = projetoId, AtividadeId = periodo.AtividadeId,
                DataInicio = DateOnly.FromDateTime(periodo.DataInicio), DataFim = periodo.DataFim.HasValue ? DateOnly.FromDateTime(periodo.DataFim.Value) : null,
                UsuarioId = periodo.UsuarioId, Etapa = periodo.Etapa });
            Assert.Contains(filtrados.Itens, e => e.Id == periodo.Id);
        }
        var autores = await execucoes.UsuariosParaFiltroAsync();
        Assert.Equal(await context.Execucoes.Where(e => e.UsuarioId != null).Select(e => e.UsuarioId).Distinct().CountAsync(), autores.Count);
        var modelos = new ModeloRelatorioRepository(factory, ator);
        Assert.Equal(await context.ModelosRelatorio.CountAsync(), (await modelos.PesquisarAsync(new())).Total);
        Assert.Equal(await context.TiposModelo.CountAsync(), (await modelos.ObterTiposAsync()).Count);
        var controladorModelos = new JustDoTheWork.Application.Services.ModeloRelatorioService(modelos, new JustDoTheWork.Infrastructure.Documents.DocumentoModeloService(new JustDoTheWork.Infrastructure.Documents.DocumentoDescricaoService()));
        foreach (var resumo in (await modelos.PesquisarAsync(new())).Itens)
        {
            var modelo = await controladorModelos.BuscarPorIdAsync(resumo.Id);
            Assert.True(modelo.DocumentoValido, $"Modelo {modelo.Id} não pôde ser interpretado.");
        }
        var relatorios = new RelatorioExecucaoRepository(factory, ator);
        Assert.All(await relatorios.ModelosDisponiveisAsync(), m => Assert.True(m.Ativo));
        var modeloDisponivel = (await relatorios.ModelosDisponiveisAsync()).FirstOrDefault();
        var emissor = paginaUsuarios.Itens.FirstOrDefault(u => u.TipoUsuario == FluxoAtividade.TechLead);
        if (modeloDisponivel is not null && emissor is not null && paginaExecucoes.Itens.Count > 0)
        {
            ator.Sessao = BancoTeste.Sessao(emissor.Id, FluxoAtividade.TechLead);
            var documentos = new JustDoTheWork.Infrastructure.Documents.DocumentoModeloService(new JustDoTheWork.Infrastructure.Documents.DocumentoDescricaoService());
            var controlador = new JustDoTheWork.Application.Services.RelatorioExecucaoService(relatorios, documentos, new RelogioAplicacao(TimeProvider.System));
            var impressao = await controlador.PrepararAsync(new() { ExecucaoIds = [paginaExecucoes.Itens[0].Id], ModeloId = modeloDisponivel.Id });
            Assert.Single(impressao.Registros);
        }
    }
}

public sealed class SqlServerLeituraFactAttribute : FactAttribute
{
    public SqlServerLeituraFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("JDW_TESTAR_SQL_EXISTENTE") != "1")
            Skip = "Defina JDW_TESTAR_SQL_EXISTENTE=1 para validar somente leituras no SQL Server local configurado.";
    }
}
