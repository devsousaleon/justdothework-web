using JustDoTheWork.Controller;
using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class FluxoRepositoryTests
{
    [Fact]
    public async Task FluxoCompletoPreservaEtapasResponsaveisEExecucoes()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        Assert.Equal(StatusAtividade.Executando, (await banco.LerAsync()).Status);
        await banco.ControllerExecucoes.PausarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await using (var context = banco.CreateDbContext()) Assert.NotNull((await context.Execucoes.SingleAsync()).DataFim);
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await AvancarAsync(banco, 202);
        Assert.NotNull(await banco.Atividades.BuscarPorIdAsync(8));
        banco.Atual.Sessao = BancoTeste.Sessao(202, FluxoAtividade.Desenvolvedor);
        Assert.Equal(EtapaAtividade.Desenvolvedor, (await banco.LerAsync()).Etapa);
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await AvancarAsync(banco, 303);
        banco.Atual.Sessao = BancoTeste.Sessao(303, FluxoAtividade.QATester);
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await AvancarAsync(banco, null);
        var final = await banco.LerAsync();
        Assert.Equal(StatusAtividade.Finalizado, final.Status);
        Assert.Equal(EtapaAtividade.Finalizada, final.Etapa);
        Assert.NotNull(final.DataFinalizacao);
        await using var verificacao = banco.CreateDbContext();
        Assert.Equal(4, await verificacao.Execucoes.CountAsync());
        Assert.False(await verificacao.Execucoes.AnyAsync(e => e.DataFim == null));
    }

    [Fact]
    public async Task FalhaNaExecucaoReverteTambemAAlteracaoDeStatus()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await using (var context = banco.CreateDbContext())
            await context.Database.ExecuteSqlRawAsync("CREATE TRIGGER RejeitarExecucao BEFORE INSERT ON Execucao BEGIN SELECT RAISE(ABORT, 'Falha de teste'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(async () => await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync())));
        Assert.Equal(StatusAtividade.Pendente, (await banco.LerAsync()).Status);
        await using var verificacao = banco.CreateDbContext();
        Assert.Equal(0, await verificacao.Execucoes.CountAsync());
    }

    [Fact]
    public async Task VersaoAntigaNaoSobrescreveAtividadeAtualizada()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var antiga = BancoTeste.Versao(await banco.LerAsync());
        await banco.ControllerExecucoes.IniciarAsync(8, antiga);
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ControllerAtividades.EdicaoAsync(8,
            new EditarAtividadeDTO { Nome = "Não deve salvar", ProjetoId = 7, Versao = antiga }));
        Assert.Equal(ErroNegocio.Conflito, erro.Erro);
        Assert.Equal("Atividade de teste", (await banco.LerAsync()).Nome);
    }

    [Fact]
    public async Task DestinoInvalidoNaoMudaEtapaNemFechaExecucao()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => AvancarAsync(banco, 404));
        Assert.Equal(EtapaAtividade.Historiador, (await banco.LerAsync()).Etapa);
        await using var context = banco.CreateDbContext();
        Assert.Null((await context.Execucoes.SingleAsync()).DataFim);
    }

    [Fact]
    public async Task HistoriadorVeTodasAsAtividadesETechLeadNaoIniciaExecucoesComoEspecialista()
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(505, FluxoAtividade.Historiador);
        Assert.Single((await banco.Atividades.PesquisarAsync(new())).Itens);
        Assert.NotNull(await banco.Atividades.BuscarPorIdAsync(8));
        await banco.ControllerAtividades.EdicaoAsync(8, new() { Nome = "Editada por outro analista", ProjetoId = 7, Versao = BancoTeste.Versao(await banco.LerAsync()) });
        Assert.Equal("Editada por outro analista", (await banco.LerAsync()).Nome);
        Assert.Equal(101, (await banco.LerAsync()).UsuarioResponsavelId);
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        Assert.Single((await banco.Atividades.PesquisarAsync(new())).Itens);
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(async () => await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync())));
        Assert.Equal(ErroNegocio.AcessoNegado, erro.Erro);
    }

    [Fact]
    public async Task CriacaoPeloHistoriadorIgnoraResponsavelEnviadoEUsaRelogioBrasileiro()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var id = await banco.ControllerAtividades.InclusaoAsync(new() { Nome = "Nova", ProjetoId = 7, UsuarioResponsavelId = 404 });
        var atividade = await banco.LerAsync(id);
        Assert.Equal(101, atividade.UsuarioResponsavelId);
        Assert.Equal(StatusAtividade.Pendente, atividade.Status);
        Assert.Equal(new DateTime(2026, 10, 19, 12, 0, 0), atividade.DataCriacao);
    }

    [Fact]
    public async Task CancelamentoEncerraPeriodoEImpedeNovasExecucoes()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await banco.ControllerAtividades.CancelarAtividadeAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        Assert.Equal(StatusAtividade.Cancelado, (await banco.LerAsync()).Status);
        await using var context = banco.CreateDbContext();
        Assert.NotNull((await context.Execucoes.SingleAsync()).DataFim);
        await Assert.ThrowsAsync<ExcecaoNegocio>(async () => await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync())));
    }

    [Fact]
    public async Task AtividadeComExecucaoNaoPodeSerExcluida()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await banco.ControllerExecucoes.EncerrarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(async () => await banco.ControllerAtividades.ExclusaoAsync(8, BancoTeste.Versao(await banco.LerAsync())));
        Assert.Equal(ErroNegocio.Conflito, erro.Erro);
    }

    private static async Task AvancarAsync(BancoTeste banco, int? destino)
    {
        var versao = BancoTeste.Versao(await banco.LerAsync());
        await banco.ControllerAtividades.AvancarAtividadeAsync(8, new AvancarAtividadeDTO
        {
            Nome = "Atividade de teste", ProjetoId = 7, DescricaoHtml = "<p>Requisitos da atividade de teste.</p>", Versao = versao, UsuarioDestinoId = destino,
        });
    }
}
