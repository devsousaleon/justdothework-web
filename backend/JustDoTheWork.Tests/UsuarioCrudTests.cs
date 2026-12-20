using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using JustDoTheWork.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class UsuarioCrudTests
{
    [Fact]
    public async Task ValidacoesObrigatoriasELimitesNaoPersistemCadastroInvalido()
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        var controller = new UsuarioService(banco.Usuarios, new SenhaService(), banco.Atual);
        CriarUsuarioDTO Valido() => new() { Nome = "Teste", Logon = "novo", Senha = "senha@123", TipoUsuarioId = 11 };
        Action<CriarUsuarioDTO>[] invalidar = [dados => dados.Nome = " ", dados => dados.Logon = " ", dados => dados.Senha = " ", dados => dados.TipoUsuarioId = 0,
            dados => dados.Nome = new string('a', 31), dados => dados.Logon = new string('a', 31), dados => dados.Senha = new string('á', 37)];
        foreach (var alterar in invalidar)
        {
            var dados = Valido();
            alterar(dados);
            var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.InclusaoAsync(dados));
            Assert.Equal(ErroNegocio.Validacao, erro.Erro);
        }
        await using var context = banco.CreateDbContext();
        Assert.Equal(5, await context.Usuarios.CountAsync());
    }

    [Fact]
    public async Task SenhaVaziaNaEdicaoPreservaHashENovaSenhaRespeitaEspacos()
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        var controller = new UsuarioService(banco.Usuarios, new SenhaService(), banco.Atual);
        var id = await controller.InclusaoAsync(new() { Nome = "Pessoa", Logon = "pessoa", Senha = "senha anterior", TipoUsuarioId = 22 });
        string original;
        await using (var context = banco.CreateDbContext()) original = (await context.Usuarios.SingleAsync(u => u.Id == id)).Senha;
        foreach (var senha in new string?[] { null, "", "   " })
        {
            await controller.EdicaoAsync(id, new() { Nome = " Nome atualizado ", Logon = " pessoa ", TipoUsuarioId = 22, Senha = senha });
            await using var context = banco.CreateDbContext();
            Assert.Equal(original, (await context.Usuarios.SingleAsync(u => u.Id == id)).Senha);
        }
        await controller.EdicaoAsync(id, new() { Nome = "Nome atualizado", Logon = "pessoa", TipoUsuarioId = 22, Senha = " nova senha " });
        await using var final = banco.CreateDbContext();
        var salvo = await final.Usuarios.SingleAsync(u => u.Id == id);
        Assert.Equal("Nome atualizado", salvo.Nome);
        Assert.True(BCrypt.Net.BCrypt.Verify(" nova senha ", salvo.Senha));
        Assert.False(BCrypt.Net.BCrypt.Verify("nova senha", salvo.Senha));
        Assert.False(BCrypt.Net.BCrypt.Verify("senha anterior", salvo.Senha));
    }

    [Theory]
    [InlineData("responsavel")]
    [InlineData("ultimo-desenvolvedor")]
    [InlineData("execucao")]
    public async Task ExclusaoProtegeTodosOsVinculosSemApagarHistorico(string vinculo)
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        await using (var context = banco.CreateDbContext())
        {
            var atividade = await context.Atividades.SingleAsync();
            if (vinculo == "responsavel") atividade.UsuarioResponsavelId = 202;
            if (vinculo == "ultimo-desenvolvedor") atividade.UltimoDesenvolvedorId = 202;
            if (vinculo == "execucao") context.Execucoes.Add(new Execucao { AtividadeId = 8, UsuarioId = 202, Etapa = EtapaAtividade.Desenvolvedor, DataInicio = new(2026, 10, 19, 10, 0, 0), DataFim = new(2026, 10, 19, 11, 0, 0) });
            await context.SaveChangesAsync();
        }
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.Usuarios.ExclusaoAsync(202));
        Assert.Equal(ErroNegocio.Conflito, erro.Erro);
        await using var final = banco.CreateDbContext();
        Assert.True(await final.Usuarios.AnyAsync(u => u.Id == 202));
        Assert.Equal(1, await final.Atividades.CountAsync());
        Assert.Equal(vinculo == "execucao" ? 1 : 0, await final.Execucoes.CountAsync());
    }

    [Theory]
    [InlineData(101, FluxoAtividade.Historiador)]
    [InlineData(202, FluxoAtividade.Desenvolvedor)]
    [InlineData(303, FluxoAtividade.QATester)]
    public async Task PerfisComunsNaoPodemIncluirEditarOuExcluir(int id, string tipo)
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(id, tipo);
        var controller = new UsuarioService(banco.Usuarios, new SenhaService(), banco.Atual);
        Assert.Equal(ErroNegocio.AcessoNegado, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.InclusaoAsync(new() { Nome = "Novo", Logon = "novo", Senha = "senha", TipoUsuarioId = 11 }))).Erro);
        Assert.Equal(ErroNegocio.AcessoNegado, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.EdicaoAsync(404, new() { Nome = "Alterado", Logon = "lead", TipoUsuarioId = 44 }))).Erro);
        Assert.Equal(ErroNegocio.AcessoNegado, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.ExclusaoAsync(404))).Erro);
        await using var final = banco.CreateDbContext();
        Assert.Equal(5, await final.Usuarios.CountAsync());
        Assert.Equal("Tech Lead", (await final.Usuarios.SingleAsync(u => u.Id == 404)).Nome);
    }
}
