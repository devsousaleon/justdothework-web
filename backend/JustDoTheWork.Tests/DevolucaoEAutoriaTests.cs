using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class DevolucaoEAutoriaTests
{
    [Fact]
    public async Task CadaPeriodoRegistraAutorEEtapaETesterDevolveAoDesenvolvedorDaUltimaExecucao()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await Iniciar(banco);
        await Avancar(banco, 202);
        banco.Atual.Sessao = BancoTeste.Sessao(202, FluxoAtividade.Desenvolvedor);
        await Iniciar(banco);
        await banco.ControllerExecucoes.PausarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await Iniciar(banco);
        await Avancar(banco, 303);
        banco.Atual.Sessao = BancoTeste.Sessao(303, FluxoAtividade.QATester);
        await Iniciar(banco);
        // A execução auditada prevalece sobre um vínculo auxiliar, sem inferir autoria pelo responsável atual.
        await using (var contexto = banco.CreateDbContext())
        {
            contexto.Usuarios.Add(new Usuario { Id = 707, Nome = "Outro desenvolvedor", Logon = "dev2", TipoUsuarioId = 22 });
            (await contexto.Atividades.SingleAsync()).UltimoDesenvolvedorId = 707;
            await contexto.SaveChangesAsync();
        }
        await banco.ControllerAtividades.DevolverDesenvolvedorAsync(8, new()
        { Nome = "Correções solicitadas", ProjetoId = 7, DescricaoHtml = "<p>Corrigir o teste descrito.</p>", Versao = BancoTeste.Versao(await banco.LerAsync()) });
        var devolvida = await banco.LerAsync();
        Assert.Equal(EtapaAtividade.Desenvolvedor, devolvida.Etapa);
        Assert.Equal(StatusAtividade.Pendente, devolvida.Status);
        Assert.Equal(202, devolvida.UsuarioResponsavelId);
        Assert.Null(devolvida.DataFinalizacao);
        banco.Atual.Sessao = BancoTeste.Sessao(202, FluxoAtividade.Desenvolvedor);
        await Iniciar(banco);
        await Avancar(banco, 303);
        banco.Atual.Sessao = BancoTeste.Sessao(303, FluxoAtividade.QATester);
        await Iniciar(banco);
        await Avancar(banco, null);
        var concluida = await banco.LerAsync();
        Assert.Equal(EtapaAtividade.Finalizada, concluida.Etapa);
        Assert.Equal(StatusAtividade.Finalizado, concluida.Status);
        Assert.NotNull(concluida.DataFinalizacao);
        await using var final = banco.CreateDbContext();
        var periodos = await final.Execucoes.OrderBy(e => e.Id).ToListAsync();
        Assert.Equal(new int?[] { 101, 202, 202, 303, 202, 303 }, periodos.Select(e => e.UsuarioId));
        Assert.Equal(new EtapaAtividade?[] { EtapaAtividade.Historiador, EtapaAtividade.Desenvolvedor, EtapaAtividade.Desenvolvedor, EtapaAtividade.QATester, EtapaAtividade.Desenvolvedor, EtapaAtividade.QATester }, periodos.Select(e => e.Etapa));
        Assert.All(periodos, periodo => { Assert.NotNull(periodo.DataFim); Assert.True(periodo.DataFim >= periodo.DataInicio); });
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        var consulta = await banco.Execucoes.PesquisarAsync(new() { AtividadeId = 8 });
        Assert.Equal(6, consulta.Total);
        Assert.All(consulta.Itens, periodo => Assert.NotEqual("Autoria não registrada", periodo.Usuario));
    }

    [Fact]
    public async Task HistoricoLegadoSemAutorNaoInventaDesenvolvedorERollbackPreservaExecucaoAberta()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await using (var contexto = banco.CreateDbContext())
        {
            var atividade = await contexto.Atividades.SingleAsync();
            atividade.Etapa = EtapaAtividade.QATester;
            atividade.UsuarioResponsavelId = 303;
            contexto.Execucoes.Add(new() { AtividadeId = 8, DataInicio = new(2026, 1, 1), DataFim = new(2026, 1, 2) });
            await contexto.SaveChangesAsync();
        }
        banco.Atual.Sessao = BancoTeste.Sessao(303, FluxoAtividade.QATester);
        await Iniciar(banco);
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => Devolver(banco));
        Assert.Equal(ErroNegocio.Conflito, erro.Erro);
        Assert.Equal(EtapaAtividade.QATester, (await banco.LerAsync()).Etapa);
        await using var final = banco.CreateDbContext();
        Assert.Single(await final.Execucoes.Where(e => e.DataFim == null).ToListAsync());
        var antigo = (await banco.Execucoes.PesquisarAsync(new())).Itens.Single(e => e.UsuarioId == null);
        Assert.Null(antigo.Etapa);
        Assert.Equal("Autoria não registrada", antigo.Usuario);
    }

    [Fact]
    public async Task HistoriadorNaoPodeDevolverEAtividadeCanceladaNaoPodeReabrir()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => Devolver(banco));
        await Iniciar(banco);
        await banco.ControllerAtividades.CancelarAtividadeAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => Iniciar(banco));
        await using var final = banco.CreateDbContext();
        Assert.All(await final.Execucoes.ToListAsync(), periodo => Assert.NotNull(periodo.DataFim));
    }

    private static async Task Iniciar(BancoTeste banco) => await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
    private static async Task Avancar(BancoTeste banco, int? destino) => await banco.ControllerAtividades.AvancarAtividadeAsync(8,
        new() { Nome = "Atividade de teste", ProjetoId = 7, DescricaoHtml = "<p>Requisitos preenchidos.</p>", UsuarioDestinoId = destino, Versao = BancoTeste.Versao(await banco.LerAsync()) });
    private static async Task Devolver(BancoTeste banco) => await banco.ControllerAtividades.DevolverDesenvolvedorAsync(8,
        new() { Nome = "Atividade de teste", ProjetoId = 7, Versao = BancoTeste.Versao(await banco.LerAsync()) });
}
