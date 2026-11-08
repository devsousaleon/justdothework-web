using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using JustDoTheWork.Infrastructure.Repository;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class FilaCompartilhadaTests
{
    [Theory]
    [InlineData(EtapaAtividade.Desenvolvedor, FluxoAtividade.Desenvolvedor, 202, 22)]
    [InlineData(EtapaAtividade.QATester, FluxoAtividade.QATester, 303, 33)]
    public async Task PendenteCompartilhadaAssumeUsuarioAoIniciarEPausaPermanecePrivada(EtapaAtividade etapa, string tipo, int anterior, int tipoId)
    {
        await using var banco = await Preparar(etapa, anterior, tipoId);
        banco.Atual.Sessao = BancoTeste.Sessao(anterior, tipo);
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ControllerAtividades.AvancarAtividadeAsync(8, new() { Nome = "Sem assumir", ProjetoId = 7, DescricaoHtml = "<p>Requisitos</p>", UsuarioDestinoId = etapa == EtapaAtividade.Desenvolvedor ? 303 : null, Versao = BancoTeste.Versao(new() { Status = StatusAtividade.Pendente, Etapa = etapa, UsuarioResponsavelId = anterior }) }));
        banco.Atual.Sessao = BancoTeste.Sessao(606, tipo);
        Assert.Single((await banco.Atividades.PesquisarAsync(new())).Itens);
        var pendente = await banco.ControllerAtividades.BuscarPorIdAsync(8);
        await banco.ControllerExecucoes.IniciarAsync(8, Versao(pendente));
        var assumida = await banco.LerAsync();
        Assert.Equal(606, assumida.UsuarioResponsavelId);
        Assert.Equal(StatusAtividade.Executando, assumida.Status);
        await using (var context = banco.CreateDbContext()) Assert.Equal(606, (await context.Execucoes.SingleAsync()).UsuarioId);
        banco.Atual.Sessao = BancoTeste.Sessao(anterior, tipo);
        Assert.Empty((await banco.Atividades.PesquisarAsync(new())).Itens);
        Assert.Null(await banco.Atividades.BuscarPorIdAsync(8));
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ControllerExecucoes.IniciarAsync(8, Versao(pendente)));
        banco.Atual.Sessao = BancoTeste.Sessao(606, tipo);
        await banco.ControllerExecucoes.PausarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        banco.Atual.Sessao = BancoTeste.Sessao(anterior, tipo);
        Assert.Null(await banco.Atividades.BuscarPorIdAsync(8));
        banco.Atual.Sessao = BancoTeste.Sessao(606, tipo);
        await banco.ControllerAtividades.AlterarStatusAsync(8, new() { StatusAtual = StatusAtividade.Pausado, EtapaAtual = etapa, UsuarioResponsavelAtualId = 606, NovoStatus = StatusAtividade.Pendente });
        banco.Atual.Sessao = BancoTeste.Sessao(anterior, tipo);
        Assert.NotNull(await banco.Atividades.BuscarPorIdAsync(8));
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await using var final = banco.CreateDbContext();
        Assert.Equal(anterior, (await banco.LerAsync()).UsuarioResponsavelId);
        Assert.Single(await final.Execucoes.Where(e => e.DataFim == null).ToListAsync());
        Assert.Equal(2, await final.Execucoes.CountAsync());
    }

    [Fact]
    public async Task FalhaNaAberturaDoPeriodoReverteTambemQuemAssumiu()
    {
        await using var banco = await Preparar(EtapaAtividade.Desenvolvedor, 202, 22);
        banco.Atual.Sessao = BancoTeste.Sessao(606, FluxoAtividade.Desenvolvedor);
        await using (var context = banco.CreateDbContext()) await context.Database.ExecuteSqlRawAsync("CREATE TRIGGER RejeitarPeriodo BEFORE INSERT ON Execucao BEGIN SELECT RAISE(ABORT, 'Falha isolada'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(async () => await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync())));
        Assert.Equal(202, (await banco.LerAsync()).UsuarioResponsavelId);
        Assert.Equal(StatusAtividade.Pendente, (await banco.LerAsync()).Status);
    }

    [Fact]
    public async Task RetornoDoTesterFicaReservadoAoDesenvolvedorAnterior()
    {
        await using var banco = await Preparar(EtapaAtividade.QATester, 303, 22);
        await using (var context = banco.CreateDbContext()) { (await context.Atividades.SingleAsync()).UltimoDesenvolvedorId = 202; await context.SaveChangesAsync(); }
        banco.Atual.Sessao = BancoTeste.Sessao(303, FluxoAtividade.QATester);
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await banco.ControllerAtividades.DevolverDesenvolvedorAsync(8, new() { Nome = "Correção", ProjetoId = 7, Versao = BancoTeste.Versao(await banco.LerAsync()) });
        Assert.True((await banco.LerAsync()).RetornoExclusivo);
        banco.Atual.Sessao = BancoTeste.Sessao(606, FluxoAtividade.Desenvolvedor);
        Assert.Null(await banco.Atividades.BuscarPorIdAsync(8));
        banco.Atual.Sessao = BancoTeste.Sessao(202, FluxoAtividade.Desenvolvedor);
        Assert.NotNull(await banco.Atividades.BuscarPorIdAsync(8));
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
    }

    [Fact]
    public async Task TechLeadEditaECancelaMasNaoAvancaAtividades()
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        foreach (var status in new[] { StatusAtividade.Analise, StatusAtividade.Pendente, StatusAtividade.Executando, StatusAtividade.Pausado })
        {
            await using (var context = banco.CreateDbContext()) { (await context.Atividades.SingleAsync()).Status = status; await context.SaveChangesAsync(); }
            await banco.ControllerAtividades.EdicaoAsync(8, new() { Nome = "Edição master", ProjetoId = 7, DescricaoHtml = "<p>Requisitos pelo coordenador</p>", Versao = BancoTeste.Versao(await banco.LerAsync()) });
            Assert.Equal(status, (await banco.LerAsync()).Status);
            Assert.Equal(101, (await banco.LerAsync()).UsuarioResponsavelId);
        }
        await using (var context = banco.CreateDbContext()) { (await context.Atividades.SingleAsync()).Status = StatusAtividade.Pendente; await context.SaveChangesAsync(); }
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ControllerAtividades.AvancarAtividadeAsync(8, new() { Nome = "Não encaminhar pelo master", ProjetoId = 7, DescricaoHtml = "<p>Requisitos</p>", UsuarioDestinoId = 202, Versao = BancoTeste.Versao(new() { Status = StatusAtividade.Pendente, Etapa = EtapaAtividade.Historiador, UsuarioResponsavelId = 101 }) }));
        Assert.Equal(ErroNegocio.AcessoNegado, erro.Erro);
        Assert.Equal(EtapaAtividade.Historiador, (await banco.LerAsync()).Etapa);
        await banco.ControllerAtividades.CancelarAtividadeAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        Assert.Equal(StatusAtividade.Cancelado, (await banco.LerAsync()).Status);
        await using var final = banco.CreateDbContext();
        Assert.Empty(await final.Execucoes.ToListAsync());
    }

    [Fact]
    public async Task ExecucoesPropriasContinuamAcessiveisAposMudancaDeEtapaSemExporAsDeOutros()
    {
        await using var banco = await Preparar(EtapaAtividade.Desenvolvedor, 202, 22);
        banco.Atual.Sessao = BancoTeste.Sessao(202, FluxoAtividade.Desenvolvedor);
        await banco.ControllerExecucoes.IniciarAsync(8, BancoTeste.Versao(await banco.LerAsync()));
        await banco.ControllerAtividades.AvancarAtividadeAsync(8, new() { Nome = "Para testes", ProjetoId = 7, DescricaoHtml = "<p>Requisitos</p>", UsuarioDestinoId = 303, Versao = BancoTeste.Versao(await banco.LerAsync()) });
        Assert.Null(await banco.Atividades.BuscarPorIdAsync(8));
        Assert.Single((await banco.Execucoes.PesquisarAsync(new())).Itens);
        banco.Atual.Sessao = BancoTeste.Sessao(606, FluxoAtividade.Desenvolvedor);
        Assert.Empty((await banco.Execucoes.PesquisarAsync(new())).Itens);
        banco.Atual.Sessao = BancoTeste.Sessao(505, FluxoAtividade.Historiador);
        Assert.NotNull(await banco.Atividades.BuscarPorIdAsync(8));
        Assert.Single((await new PainelRepository(banco, banco.Atual).ObterAsync()).Tarefas);
    }

    [Theory]
    [InlineData(EtapaAtividade.Historiador, 101, 202)]
    [InlineData(EtapaAtividade.Desenvolvedor, 202, 303)]
    [InlineData(EtapaAtividade.QATester, 303, null)]
    public async Task TechLeadNaoEncaminhaNemConcluiEtapasERejeicaoPreservaPeriodoAberto(EtapaAtividade etapa, int responsavel, int? destino)
    {
        await using var banco = await BancoTeste.CriarAsync();
        await using (var context = banco.CreateDbContext())
        {
            var atividade = await context.Atividades.SingleAsync();
            atividade.Etapa = etapa;
            atividade.Status = StatusAtividade.Executando;
            atividade.UsuarioResponsavelId = responsavel;
            context.Execucoes.Add(new() { AtividadeId = 8, UsuarioId = responsavel, Etapa = etapa, DataInicio = new(2026, 10, 19, 10, 0, 0) });
            await context.SaveChangesAsync();
        }
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        var versao = BancoTeste.Versao(await banco.LerAsync());
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ControllerAtividades.AvancarAtividadeAsync(8, new() { Nome = "Não alterar", ProjetoId = 7, DescricaoHtml = "<p>Requisitos</p>", UsuarioDestinoId = destino, Versao = versao }));
        Assert.Equal(ErroNegocio.AcessoNegado, erro.Erro);
        if (etapa == EtapaAtividade.QATester)
            Assert.Equal(ErroNegocio.AcessoNegado, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ControllerAtividades.DevolverDesenvolvedorAsync(8, new() { Nome = "Não devolver", ProjetoId = 7, Versao = versao }))).Erro);
        await using (var context = banco.CreateDbContext())
        {
            Assert.Equal(etapa, (await context.Atividades.SingleAsync()).Etapa);
            Assert.Equal("Atividade de teste", (await context.Atividades.SingleAsync()).Nome);
            Assert.Null((await context.Execucoes.SingleAsync()).DataFim);
        }
        await banco.ControllerAtividades.CancelarAtividadeAsync(8, versao);
        await using var final = banco.CreateDbContext();
        var periodo = await final.Execucoes.SingleAsync();
        Assert.NotNull(periodo.DataFim);
        Assert.Equal(responsavel, periodo.UsuarioId);
    }

    [Fact]
    public async Task TechLeadExcluiPendenteSemExecucoesMasHistoricoContinuaProtegido()
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        var id = await banco.ControllerAtividades.InclusaoAsync(new() { Nome = "Sem responsável", ProjetoId = 7 });
        await banco.ControllerAtividades.ExclusaoAsync(id, BancoTeste.Versao(await banco.LerAsync(id)));
        await using (var context = banco.CreateDbContext())
        {
            context.Execucoes.Add(new() { AtividadeId = 8, UsuarioId = 101, Etapa = EtapaAtividade.Historiador, DataInicio = new(2026, 10, 19), DataFim = new(2026, 10, 19, 1, 0, 0) });
            await context.SaveChangesAsync();
        }
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ControllerAtividades.ExclusaoAsync(8, BancoTeste.Versao(new() { Status = StatusAtividade.Pendente, Etapa = EtapaAtividade.Historiador, UsuarioResponsavelId = 101 })));
        Assert.Equal(ErroNegocio.Conflito, erro.Erro);
        await using var final = banco.CreateDbContext();
        Assert.Single(await final.Execucoes.ToListAsync());
    }

    private static async Task<BancoTeste> Preparar(EtapaAtividade etapa, int responsavel, int tipoId)
    {
        var banco = await BancoTeste.CriarAsync();
        await using var context = banco.CreateDbContext();
        context.Usuarios.Add(new Usuario { Id = 606, Nome = "Outro especialista", Logon = "outro", TipoUsuarioId = tipoId });
        var atividade = await context.Atividades.SingleAsync();
        atividade.Etapa = etapa;
        atividade.UsuarioResponsavelId = responsavel;
        await context.SaveChangesAsync();
        return banco;
    }
    private static VersaoAtividadeDTO Versao(AtividadeDTO atividade) => new() { StatusAtual = atividade.Status, EtapaAtual = atividade.Etapa, UsuarioResponsavelAtualId = atividade.UsuarioResponsavelId, Revisao = atividade.Revisao };
}
