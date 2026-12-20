using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using JustDoTheWork.Infrastructure.Persistence;
using JustDoTheWork.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class CadastroRepositoryTests
{
    [Fact]
    public async Task UsuarioSalvaHashNaoExibeSenhaEPreservaHashAoEditarSemSenha()
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        var controller = new UsuarioService(banco.Usuarios, new SenhaService(), banco.Atual);
        var id = await controller.InclusaoAsync(new() { Nome = " Novo usuário ", Logon = " novo ", Senha = "senha-de-teste", TipoUsuarioId = 22 });
        string hash;
        await using (var context = banco.CreateDbContext()) hash = (await context.Usuarios.SingleAsync(u => u.Id == id)).Senha;
        Assert.True(BCrypt.Net.BCrypt.Verify("senha-de-teste", hash));
        Assert.StartsWith("$2a$12$", hash);
        var resposta = await controller.BuscarPorIdAsync(id);
        Assert.Equal("novo", resposta.Logon);
        Assert.DoesNotContain("senha", JsonSerializer.Serialize(resposta), StringComparison.OrdinalIgnoreCase);
        await controller.EdicaoAsync(id, new() { Nome = "Nome editado", Logon = "novo", TipoUsuarioId = 33 });
        await using (var context = banco.CreateDbContext()) Assert.Equal(hash, (await context.Usuarios.SingleAsync(u => u.Id == id)).Senha);
        Assert.Equal("QA Tester", (await controller.BuscarPorIdAsync(id)).TipoUsuario);
        Assert.Single((await controller.PesquisarAsync(new() { Nome = "Nome editado" })).Itens);
        await controller.ExclusaoAsync(id);
        Assert.Null(await banco.Usuarios.BuscarPorIdAsync(id));
    }

    [Fact]
    public async Task TiposUsamIdsReaisEPesquisaComumNaoPermiteAdministracao()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var tipos = await banco.Usuarios.ObterTiposUsuarioAsync();
        Assert.Equal([11, 22, 33, 44], tipos.Select(t => t.Id));
        Assert.Equal(202, Assert.Single(await banco.Usuarios.PesquisarPorTipoAsync("desenvolvedor")).Id);
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.Usuarios.PesquisarAsync(new()));
        Assert.Equal(ErroNegocio.AcessoNegado, erro.Erro);
    }

    [Fact]
    public async Task LogonDuplicadoETipoInvalidoNaoSaoPersistidos()
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        var controller = new UsuarioService(banco.Usuarios, new SenhaService(), banco.Atual);
        var duplicado = await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.InclusaoAsync(new()
            { Nome = "Teste", Logon = "hist", TipoUsuarioId = 11, Senha = "senha-de-teste" }));
        Assert.Equal(ErroNegocio.Conflito, duplicado.Erro);
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.InclusaoAsync(new()
            { Nome = "Teste", Logon = "teste", TipoUsuarioId = 999, Senha = "senha-de-teste" }));
        await using var context = banco.CreateDbContext();
        Assert.Equal(5, await context.Usuarios.CountAsync());
    }

    [Fact]
    public async Task ProjetoIncluiEditaPesquisaPaginadaEProtegeVinculos()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var controller = new ProjetoService(banco.Projetos);
        var id = await controller.InclusaoAsync(new() { Nome = " Novo projeto " });
        await controller.EdicaoAsync(id, new() { Nome = "Projeto editado" });
        Assert.Equal("Projeto editado", (await controller.BuscarPorIdAsync(id)).Nome);
        var pagina = await controller.PesquisarAsync(new() { Nome = "Projeto", Pagina = 1, TamanhoPagina = 1 });
        Assert.Equal(2, pagina.Total);
        Assert.Single(pagina.Itens);
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.ExclusaoAsync(7));
        Assert.Equal(ErroNegocio.Conflito, erro.Erro);
        await controller.ExclusaoAsync(id);
        Assert.Null(await banco.Projetos.BuscarPorIdAsync(id));
    }

    [Fact]
    public async Task PeriodoIncluiDiaFinalInteiroESemProjetoLegadoContinuaVisivel()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await using (var context = banco.CreateDbContext())
        {
            (await context.Atividades.SingleAsync()).DataCriacao = new(2026, 10, 19, 23, 59, 59);
            context.Atividades.Add(new() { Nome = "Legado", ProjetoId = null, UsuarioResponsavelId = 101, Status = StatusAtividade.Pendente, DataCriacao = new(2026, 10, 20) });
            await context.SaveChangesAsync();
        }
        var resultado = await banco.ServicoAtividades.PesquisarAsync(new() { DataInicioCriacao = new(2026, 10, 19), DataFimCriacao = new(2026, 10, 19), ProjetoId = 7 });
        Assert.Single(resultado.Itens);
        var legado = Assert.Single((await banco.Atividades.PesquisarAsync(new() { Nome = "Legado" })).Itens);
        Assert.Null(legado.ProjetoId);
        Assert.Equal("Sem projeto", legado.Projeto);
        Assert.NotNull(await banco.Atividades.BuscarPorIdAsync(legado.Id));
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ServicoAtividades.PesquisarAsync(new()
            { DataInicioCriacao = new(2026, 10, 20), DataFimCriacao = new(2026, 10, 19) }));
    }

    [Fact]
    public void SenhaRespeitaLimiteEmBytesEPerfilNaoReconhecidoNaoVeAtividades()
    {
        Assert.Throws<ExcecaoNegocio>(() => new SenhaService().GerarHash(new string('á', 37)));
        var atividades = new[] { new JustDoTheWork.Domain.Entities.Atividade { Id = 1, UsuarioResponsavelId = 1 } }.AsQueryable();
        Assert.Empty(JustDoTheWork.Infrastructure.Persistence.ConsultaAtividade.Filtrar(atividades, new() { Id = 1, TipoUsuario = "Desconhecido" }));
        Assert.Empty(JustDoTheWork.Infrastructure.Persistence.ConsultaAtividade.Filtrar(atividades, null));
        var dados = new CriarUsuarioDTO { Nome = " ", Logon = "teste", Senha = "teste", TipoUsuarioId = 1 };
        Assert.False(Validator.TryValidateObject(dados, new ValidationContext(dados), [], true));
    }
}
