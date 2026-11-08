using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class FiltrosExecucoesTests
{
    private static async Task<BancoTeste> Preparar()
    {
        var banco = await BancoTeste.CriarAsync();
        await using var context = banco.CreateDbContext();
        context.Projetos.Add(new Projeto { Id = 9, Nome = "Outro projeto" });
        context.Atividades.AddRange(new Atividade { Id = 9, Nome = "Outra atividade", ProjetoId = 9 },
            new Atividade { Id = 10, Nome = "Sem projeto", UsuarioResponsavelId = 202 });
        context.Execucoes.AddRange(
            new Execucao { Id = 21, AtividadeId = 8, UsuarioId = 202, Etapa = EtapaAtividade.Desenvolvedor, DataInicio = new(2026, 10, 18, 23, 59, 59), DataFim = new(2026, 10, 19, 0, 0, 0) },
            new Execucao { Id = 22, AtividadeId = 8, UsuarioId = 202, Etapa = EtapaAtividade.Desenvolvedor, DataInicio = new(2026, 10, 19, 0, 0, 0), DataFim = new(2026, 10, 19, 23, 59, 59, 997) },
            new Execucao { Id = 23, AtividadeId = 8, UsuarioId = 303, Etapa = EtapaAtividade.QATester, DataInicio = new(2026, 10, 19, 23, 59, 59), DataFim = new(2026, 10, 20, 0, 0, 0) },
            new Execucao { Id = 24, AtividadeId = 9, UsuarioId = 303, Etapa = EtapaAtividade.QATester, DataInicio = new(2026, 10, 20, 10, 0, 0), DataFim = new(2026, 10, 20, 11, 0, 0) },
            new Execucao { Id = 25, AtividadeId = 8, UsuarioId = 202, Etapa = EtapaAtividade.Desenvolvedor, DataInicio = new(2026, 10, 19, 9, 0, 0) },
            new Execucao { Id = 26, AtividadeId = 10, DataInicio = new(2026, 10, 17), DataFim = new(2026, 10, 18) });
        await context.SaveChangesAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        return banco;
    }

    [Fact]
    public async Task FiltrosCombinamProjetoPeriodoEtapaAutorComPaginacaoEAtividade()
    {
        await using var banco = await Preparar();
        var filtro = new FiltroPesquisaExecucaoDTO { ProjetoId = 7, DataInicio = new(2026, 10, 19), DataFim = new(2026, 10, 19), Etapa = EtapaAtividade.Desenvolvedor, UsuarioId = 202, TamanhoPagina = 1 };
        var resultado = await banco.ControllerExecucoes.PesquisarAsync(filtro);
        Assert.Equal(22, Assert.Single(resultado.Itens).Id);
        filtro.DataFim = null;
        resultado = await banco.ControllerExecucoes.PesquisarAsync(filtro);
        Assert.Equal(2, resultado.Total); Assert.Equal(25, Assert.Single(resultado.Itens).Id);
        filtro.Pagina = 2;
        Assert.Equal(22, Assert.Single((await banco.ControllerExecucoes.PesquisarAsync(filtro)).Itens).Id);
        filtro.AtividadeId = 9;
        Assert.Empty((await banco.ControllerExecucoes.PesquisarAsync(filtro)).Itens);
        Assert.Equal(6, (await banco.ControllerExecucoes.PesquisarAsync(new())).Total);
    }

    [Fact]
    public async Task DatasUsamInicioEFimReaisIncluemLimitesEFimExcluiAbertas()
    {
        await using var banco = await Preparar();
        Assert.Equal([21, 22, 26], (await banco.ControllerExecucoes.PesquisarAsync(new() { DataFim = new(2026, 10, 19) })).Itens.Select(e => e.Id).Order());
        Assert.Equal([22, 23, 24, 25], (await banco.ControllerExecucoes.PesquisarAsync(new() { DataInicio = new(2026, 10, 19) })).Itens.Select(e => e.Id).Order());
        Assert.Equal(22, Assert.Single((await banco.ControllerExecucoes.PesquisarAsync(new() { DataInicio = new(2026, 10, 19), DataFim = new(2026, 10, 19) })).Itens).Id);
        Assert.Equal(5, (await banco.ControllerExecucoes.PesquisarAsync(new() { DataFim = DateOnly.MaxValue })).Total);
    }

    [Fact]
    public async Task CadaFiltroFuncionaSozinhoESemProjetoOuAutorLegadoContinuaAcessivel()
    {
        await using var banco = await Preparar();
        Assert.Equal(24, Assert.Single((await banco.ControllerExecucoes.PesquisarAsync(new() { ProjetoId = 9 })).Itens).Id);
        Assert.Equal([23, 24], (await banco.ControllerExecucoes.PesquisarAsync(new() { Etapa = EtapaAtividade.QATester })).Itens.Select(e => e.Id).Order());
        Assert.Equal([21, 22, 25], (await banco.ControllerExecucoes.PesquisarAsync(new() { UsuarioId = 202 })).Itens.Select(e => e.Id).Order());
        Assert.Contains((await banco.ControllerExecucoes.PesquisarAsync(new())).Itens, e => e.Id == 26 && e.UsuarioId == null && e.Etapa == null);
    }

    [Theory]
    [InlineData(202, FluxoAtividade.Desenvolvedor, 303)]
    [InlineData(303, FluxoAtividade.QATester, 202)]
    public async Task FiltrarNaoPermiteVerPeriodosOuAutoresDeOutroUsuario(int id, string perfil, int outro)
    {
        await using var banco = await Preparar(); banco.Atual.Sessao = BancoTeste.Sessao(id, perfil);
        Assert.Empty((await banco.ControllerExecucoes.PesquisarAsync(new() { UsuarioId = outro })).Itens);
        var usuarios = await banco.ControllerExecucoes.UsuariosParaFiltroAsync();
        Assert.Equal(id, Assert.Single(usuarios).Id);
        var comAutor = await banco.ControllerExecucoes.PesquisarAsync(new() { UsuarioId = id });
        Assert.All(comAutor.Itens, e => Assert.Equal(id, e.UsuarioId));
        Assert.DoesNotContain(comAutor.Itens, e => e.Id == 26); // não inventa autoria para o legado
    }

    [Theory]
    [InlineData(404, FluxoAtividade.TechLead)] [InlineData(101, FluxoAtividade.Historiador)]
    public async Task CoordenadorEAnalistaConsultamTodosOsAutoresSemDuplicatas(int id, string perfil)
    {
        await using var banco = await Preparar(); banco.Atual.Sessao = BancoTeste.Sessao(id, perfil);
        Assert.Equal([202, 303], (await banco.ControllerExecucoes.UsuariosParaFiltroAsync()).Select(u => u.Id));
        Assert.Equal(2, (await banco.ControllerExecucoes.PesquisarAsync(new() { UsuarioId = 303 })).Total);
    }

    [Fact]
    public async Task ValidacaoRecusaPeriodoInvertidoIdsInvalidosEtapaInexistenteEDatasForaDoSql()
    {
        await using var banco = await Preparar();
        foreach (var filtro in new FiltroPesquisaExecucaoDTO[] {
            new() { DataInicio = new(2026, 10, 20), DataFim = new(2026, 10, 19) }, new() { ProjetoId = 0 }, new() { UsuarioId = -1 },
            new() { Etapa = (EtapaAtividade)99 }, new() { DataInicio = new(1752, 1, 1) }, new() { DataFim = new(1, 1, 1) },
        }) Assert.Equal(ErroNegocio.Validacao, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ControllerExecucoes.PesquisarAsync(filtro))).Erro);
    }
}
