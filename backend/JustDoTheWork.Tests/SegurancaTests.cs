using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Domain;
using JustDoTheWork.Infrastructure.Persistence;
using JustDoTheWork.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class SegurancaTests
{
    [Fact]
    public async Task SessaoEPerfilSaoLidosDoBancoEIsoladosEntreRequisicoes()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var historiador = new UsuarioAtual(banco, new IdentidadeTeste(101));
        var techLead = new UsuarioAtual(banco, new IdentidadeTeste(404));
        Assert.Equal(FluxoAtividade.Historiador, (await historiador.ObterAsync()).TipoUsuario);
        Assert.True((await techLead.ObterAsync()).EhTechLead);
        Assert.False((await historiador.ObterAsync()).EhTechLead);
        await using (var context = banco.CreateDbContext())
        {
            (await context.Usuarios.SingleAsync(u => u.Id == 101)).TipoUsuarioId = 22;
            await context.SaveChangesAsync();
        }
        Assert.Equal(FluxoAtividade.Desenvolvedor, (await new UsuarioAtual(banco, new IdentidadeTeste(101)).ObterAsync()).TipoUsuario);
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => new UsuarioAtual(banco, new IdentidadeTeste(null)).ObterAsync());
        Assert.Equal(ErroNegocio.NaoAutenticado, erro.Erro);
    }

    [Fact]
    public async Task ConfiguracaoAusenteNaoCriaBancoOuConexaoImplicita()
    {
        var factory = new JustDoTheWorkDbContextFactory(null);
        await Assert.ThrowsAsync<ConfiguracaoBancoException>(() => factory.CreateDbContextAsync());
    }

    [Fact]
    public void CredencialLocalNaoEstaNaSaidaDeBuild()
        => Assert.False(File.Exists(Path.Combine(AppContext.BaseDirectory, "appsettings.Local.json")));

    private sealed class IdentidadeTeste(int? id) : IIdentidadeRequisicao { public int? UsuarioId => id; }
}
