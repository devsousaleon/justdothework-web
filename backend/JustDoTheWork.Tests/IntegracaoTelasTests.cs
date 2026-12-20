using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AngleSharp.Html.Parser;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using JustDoTheWork.Infrastructure.Persistence;
using JustDoTheWork.Infrastructure.Persistence.Repositories;
using JustDoTheWork.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class IntegracaoTelasTests
{
    [Fact]
    public async Task RelatorioFiltraProjetoInicioFimEtapaEUsuarioPeloHttpSemAmpliarAcesso()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await PrepararSenha(banco, 404); await PrepararSenha(banco, 202);
        await using (var context = banco.CreateDbContext())
        {
            context.Execucoes.AddRange(new Execucao { Id = 21, AtividadeId = 8, UsuarioId = 202, Etapa = EtapaAtividade.Desenvolvedor, DataInicio = new(2026, 10, 19, 0, 0, 0), DataFim = new(2026, 10, 19, 23, 59, 59, 997) },
                new Execucao { Id = 22, AtividadeId = 8, UsuarioId = 303, Etapa = EtapaAtividade.QATester, DataInicio = new(2026, 10, 20, 9, 0, 0) });
            await context.SaveChangesAsync();
        }
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/execucoes/usuarios")).StatusCode);
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "lead", senha = Senha })).EnsureSuccessStatusCode();
        const string busca = "/api/v1/execucoes?projetoId=7&dataInicio=2026-10-19&dataFim=2026-10-19&etapa=2&usuarioId=202";
        Assert.Equal(21, Assert.Single((await client.GetFromJsonAsync<ResultadoPaginadoDTO<ExecucaoDTO>>(busca))!.Itens).Id);
        Assert.Empty((await client.GetFromJsonAsync<ResultadoPaginadoDTO<ExecucaoDTO>>(busca.Replace("projetoId=7", "projetoId=999")))!.Itens);
        foreach (var filtro in new[] { "dataInicio=2026-10-20&dataFim=2026-10-19", "etapa=99", "usuarioId=0", "projetoId=-1", "dataFim=1752-12-31", "dataInicio=invalida" })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/execucoes?" + filtro)).StatusCode);
        Assert.Equal([202, 303], (await client.GetFromJsonAsync<UsuarioSelecaoDTO[]>("/api/v1/execucoes/usuarios"))!.Select(u => u.Id));
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "dev", senha = Senha })).EnsureSuccessStatusCode();
        Assert.Empty((await client.GetFromJsonAsync<ResultadoPaginadoDTO<ExecucaoDTO>>("/api/v1/execucoes?usuarioId=303"))!.Itens);
        Assert.Equal(202, Assert.Single((await client.GetFromJsonAsync<UsuarioSelecaoDTO[]>("/api/v1/execucoes/usuarios"))!).Id);
    }

    [Fact]
    public async Task ModelosEImpressaoFuncionamViaHttpComCookieCsrfValidacoesEPermissoes()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await PrepararSenha(banco, 404); await PrepararSenha(banco, 202);
        await using (var context = banco.CreateDbContext())
        {
            context.Execucoes.Add(new Execucao { Id = 21, AtividadeId = 8, UsuarioId = 202, Etapa = EtapaAtividade.Desenvolvedor, DataInicio = new(2026, 10, 19, 8, 0, 0) });
            await context.SaveChangesAsync();
        }
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true, AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/modelos-impressao")).StatusCode);
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "lead", senha = Senha })).EnsureSuccessStatusCode();
        await Token(client);
        var tipos = await client.GetFromJsonAsync<TipoModeloDTO[]>("/api/v1/modelos-impressao/tipos");
        Assert.Contains(tipos!, t => t.Id == 77);
        var campos = await client.GetFromJsonAsync<CampoModeloDTO[]>("/api/v1/modelos-impressao/campos");
        Assert.Contains(campos!, c => c.Nome == "Comum.DataPorExtenso"); Assert.DoesNotContain(campos!, c => c.Nome == "Usuario.Senha");
        var semModelo = await client.PostAsJsonAsync("/api/v1/relatorios/execucoes/impressao", new { execucaoIds = new[] { 21 } });
        Assert.Equal(HttpStatusCode.BadRequest, semModelo.StatusCode); Assert.Contains("Nenhum modelo ativo", await semModelo.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/modelos-impressao", new { descricao = " ", tipoModeloId = 77 })).StatusCode);
        var inclusao = await client.PostAsJsonAsync("/api/v1/modelos-impressao", new { descricao = "Relatório HTTP", tipoModeloId = 77, ativo = true, textoHtml = "<h1>Execuções</h1><p>{{Execucao.Usuario}} / {{Usuario.Nome}} / {{Execucao.Id}}</p>" });
        Assert.Equal(HttpStatusCode.Created, inclusao.StatusCode);
        var endereco = inclusao.Headers.Location!.ToString();
        var modelo = (await client.GetFromJsonAsync<ModeloRelatorioDTO>(endereco))!;
        Assert.True(modelo.DocumentoValido); Assert.NotNull(modelo.Texto);
        var lista = (await client.GetFromJsonAsync<ResultadoPaginadoDTO<ModeloResumoDTO>>("/api/v1/modelos-impressao?nome=HTTP&ativo=true&tipoModeloId=77"))!;
        Assert.Equal(modelo.Id, Assert.Single(lista.Itens).Id);
        var resposta = await client.PostAsJsonAsync("/api/v1/relatorios/execucoes/impressao", new { execucaoIds = new[] { 21 }, modeloId = modelo.Id });
        resposta.EnsureSuccessStatusCode();
        var documento = (await resposta.Content.ReadFromJsonAsync<ImpressaoExecucoesDTO>())!;
        Assert.Contains("Desenvolvedor / Tech Lead / 21", new HtmlParser().ParseDocument(Assert.Single(documento.Registros).Html).Body!.TextContent);
        Assert.DoesNotContain("hash-teste", await resposta.Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/relatorios/execucoes/impressao", new { execucaoIds = new[] { 21 }, modeloId = modelo.Id })).StatusCode);
        await Token(client);
        (await client.PutAsJsonAsync(endereco, new { descricao = "HTTP editado", tipoModeloId = 77, ativo = false, texto = modelo.Texto, revisao = modelo.Revisao })).EnsureSuccessStatusCode();
        var antigo = new HttpRequestMessage(HttpMethod.Delete, endereco) { Content = JsonContent.Create(new { revisao = modelo.Revisao }) };
        Assert.Equal(HttpStatusCode.Conflict, (await client.SendAsync(antigo)).StatusCode);
        var editado = (await client.GetFromJsonAsync<ModeloRelatorioDTO>(endereco))!;
        Assert.Equal(modelo.Id, Assert.Single((await client.GetFromJsonAsync<ResultadoPaginadoDTO<ModeloResumoDTO>>("/api/v1/modelos-impressao?ativo=false"))!.Itens).Id);
        var excluir = new HttpRequestMessage(HttpMethod.Delete, endereco) { Content = JsonContent.Create(new { revisao = editado.Revisao }) };
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(excluir)).StatusCode);
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "dev", senha = Senha })).EnsureSuccessStatusCode();
        await Token(client);
        foreach (var caminho in new[] { "/api/v1/modelos-impressao", "/api/v1/modelos-impressao/tipos", "/api/v1/modelos-impressao/campos", "/api/v1/relatorios/execucoes/modelos" })
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(caminho)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/relatorios/execucoes/impressao", new { execucaoIds = new[] { 21 } })).StatusCode);
    }

    private const string Senha = "Senha-isolada@123";
    private static WebApplicationFactory<Program> CriarApi(BancoTeste banco) => new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
        .UseEnvironment("Development").ConfigureServices(services =>
        {
            services.AddSingleton<IDbContextFactory<JustDoTheWorkDbContext>>(banco);
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        }));

    private static async Task PrepararSenha(BancoTeste banco, int id)
    {
        await using var context = banco.CreateDbContext();
        (await context.Usuarios.SingleAsync(u => u.Id == id)).Senha = new SenhaService().GerarHash(Senha);
        await context.SaveChangesAsync();
    }

    private static async Task<string> Token(HttpClient client)
    {
        using var dados = JsonDocument.Parse(await client.GetStringAsync("/api/v1/antiforgery"));
        var token = dados.RootElement.GetProperty("token").GetString()!;
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
        return token;
    }

    [Fact]
    public async Task LoginValidaBancoCookieSessaoTokenRenovadoELogout()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await PrepararSenha(banco, 404);
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true, AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "lead", senha = Senha })).StatusCode);
        await Token(client);
        foreach (var dados in new[] { new { logon = "ausente", senha = Senha }, new { logon = "lead", senha = "errada" } })
        {
            var falha = await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", dados);
            Assert.Equal(HttpStatusCode.Unauthorized, falha.StatusCode);
            Assert.Contains("Logon ou senha incorretos", await falha.Content.ReadAsStringAsync());
        }
        var login = await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = " lead ", senha = Senha });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.DoesNotContain("senha", await login.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        var cookie = login.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("JustDoTheWork.Session=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(404, (await client.GetFromJsonAsync<UsuarioSessaoDTO>("/api/v1/autenticacao/sessao"))!.Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/v1/autenticacao/sair", null)).StatusCode);
        await Token(client);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/v1/autenticacao/sair", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/autenticacao/sessao")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/usuarios")).StatusCode);
    }

    [Fact]
    public async Task TelasBuscamDadosReaisFiltramPaginamERespeitamPerfil()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await PrepararSenha(banco, 404);
        await PrepararSenha(banco, 101);
        await using (var context = banco.CreateDbContext())
        {
            (await context.Atividades.SingleAsync()).DataCriacao = new DateTime(2026, 10, 19, 23, 59, 0);
            context.Atividades.Add(new Atividade { Id = 9, Nome = "Outra atividade", ProjetoId = 7, UsuarioResponsavelId = 505,
                Status = StatusAtividade.Finalizado, Etapa = EtapaAtividade.Finalizada, DataCriacao = new(2026, 10, 18) });
            await context.SaveChangesAsync();
        }
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "lead", senha = Senha })).EnsureSuccessStatusCode();
        var usuarios = await client.GetFromJsonAsync<ResultadoPaginadoDTO<UsuarioDTO>>("/api/v1/usuarios?nome=ador&pagina=2&tamanhoPagina=1");
        Assert.Equal(2, usuarios!.Total);
        Assert.Single(usuarios.Itens);
        var atividades = await client.GetFromJsonAsync<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>>("/api/v1/atividades?nome=teste&projetoId=7&status=2&dataInicioCriacao=2026-10-19&dataFimCriacao=2026-10-19");
        Assert.Equal(8, Assert.Single(atividades!.Itens).Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/atividades?dataInicioCriacao=2026-10-20&dataFimCriacao=2026-10-19")).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<ResultadoPaginadoDTO<UsuarioDTO>>("/api/v1/usuarios?nome=inexistente"))!.Itens);
        Assert.Equal(404, (await client.GetFromJsonAsync<UsuarioDTO>("/api/v1/usuarios/404"))!.Id);
        Assert.Equal(8, (await client.GetFromJsonAsync<AtividadeDTO>("/api/v1/atividades/8"))!.Id);
        Assert.Single((await client.GetFromJsonAsync<PainelDTO>("/api/v1/painel"))!.Tarefas);
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "hist", senha = Senha })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/atividades/9")).StatusCode);
        var painel = (await client.GetFromJsonAsync<PainelDTO>("/api/v1/painel"))!;
        Assert.Single(painel.Tarefas);
        Assert.Equal(7, painel.Projeto!.Id);
        Assert.Equal(1, Assert.Single(painel.Projeto.Situacoes).Quantidade);
        await Token(client);
        var versao = new { statusAtual = 2, etapaAtual = 1, usuarioResponsavelAtualId = 101, novoStatus = 3 };
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/atividades/8/status", versao)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/v1/atividades/8/status", versao)).StatusCode);
        await using var final = banco.CreateDbContext();
        Assert.Single(await final.Execucoes.Where(e => e.AtividadeId == 8 && e.DataFim == null).ToListAsync());
        var periodo = await final.Execucoes.SingleAsync();
        Assert.Equal(101, periodo.UsuarioId);
        Assert.Equal(EtapaAtividade.Historiador, periodo.Etapa);
    }

    [Fact]
    public async Task FichaIncluiSemDescricaoEditaDocumentoValidaVersaoEExcluiPeloHttp()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await PrepararSenha(banco, 101);
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "hist", senha = Senha })).EnsureSuccessStatusCode();
        await Token(client);

        foreach (var invalido in new[] { new { nome = " ", projetoId = 7 }, new { nome = "Nova atividade", projetoId = 0 } })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/atividades", invalido)).StatusCode);

        var inclusao = await client.PostAsJsonAsync("/api/v1/atividades", new { nome = "Nova atividade HTTP", projetoId = 7 });
        Assert.Equal(HttpStatusCode.Created, inclusao.StatusCode);
        var endereco = inclusao.Headers.Location!.ToString();
        var criada = (await client.GetFromJsonAsync<AtividadeDTO>(endereco))!;
        Assert.Null(criada.Descricao);
        Assert.False(criada.TemExecucoes);
        Assert.Equal(101, criada.UsuarioResponsavelId);
        var versao = new { statusAtual = criada.Status, etapaAtual = criada.Etapa, usuarioResponsavelAtualId = criada.UsuarioResponsavelId, revisao = criada.Revisao };

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"{endereco}/avancar-etapa", new
        {
            nome = criada.Nome, projetoId = 7, descricaoHtml = "<p><br></p>", usuarioDestinoId = 202, versao,
        })).StatusCode);

        var edicao = new { nome = "Documento atualizado HTTP", projetoId = 7, descricaoHtml = "<h1>Requisitos</h1><p><strong>Validar</strong> o fluxo.</p>", versao };
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(endereco, edicao)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync(endereco, edicao)).StatusCode);
        var atualizada = (await client.GetFromJsonAsync<AtividadeDTO>(endereco))!;
        Assert.Equal(edicao.nome, atualizada.Nome);
        Assert.True(atualizada.DescricaoValida);
        Assert.Contains("<strong>Validar</strong>", atualizada.DescricaoHtml);
        Assert.NotEqual(criada.Revisao, atualizada.Revisao);

        using var exclusao = new HttpRequestMessage(HttpMethod.Delete, endereco)
        {
            Content = JsonContent.Create(new { statusAtual = atualizada.Status, etapaAtual = atualizada.Etapa, usuarioResponsavelAtualId = atualizada.UsuarioResponsavelId, revisao = atualizada.Revisao }),
        };
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(exclusao)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(endereco)).StatusCode);
        await using var context = banco.CreateDbContext();
        Assert.False(await context.Execucoes.AnyAsync());
    }

    [Fact]
    public async Task CadastroUsuarioIncluiEditaTrocaSenhaEExcluiComSessaoETokenReais()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await PrepararSenha(banco, 404);
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "lead", senha = Senha })).EnsureSuccessStatusCode();
        var dados = new { nome = " Pessoa HTTP ", logon = " pessoa.http ", tipoUsuarioId = 22, senha = " senha inicial " };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/usuarios", dados)).StatusCode);
        await Token(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/usuarios", new { nome = " ", logon = "novo", tipoUsuarioId = 22, senha = "teste" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/usuarios", new { nome = "Teste", logon = "novo", tipoUsuarioId = 999, senha = "teste" })).StatusCode);
        var inclusao = await client.PostAsJsonAsync("/api/v1/usuarios", dados);
        Assert.Equal(HttpStatusCode.Created, inclusao.StatusCode);
        var endereco = inclusao.Headers.Location!.ToString();
        var usuario = (await client.GetFromJsonAsync<UsuarioDTO>(endereco))!;
        Assert.Equal("Pessoa HTTP", usuario.Nome);
        Assert.Equal("pessoa.http", usuario.Logon);
        Assert.Equal(22, usuario.TipoUsuarioId);
        Assert.Equal("Desenvolvedor", usuario.TipoUsuario);
        Assert.DoesNotContain("senha", await client.GetStringAsync(endereco), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/v1/usuarios", dados)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync(endereco, new { nome = "Não sobrescrever", logon = "hist", tipoUsuarioId = 22 })).StatusCode);
        Assert.Equal(usuario.Nome, (await client.GetFromJsonAsync<UsuarioDTO>(endereco))!.Nome);

        string hashOriginal;
        await using (var context = banco.CreateDbContext()) hashOriginal = (await context.Usuarios.SingleAsync(u => u.Id == usuario.Id)).Senha;
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(endereco, new { nome = "Pessoa atualizada", logon = usuario.Logon, tipoUsuarioId = 33, senha = "" })).StatusCode);
        await using (var context = banco.CreateDbContext()) Assert.Equal(hashOriginal, (await context.Usuarios.SingleAsync(u => u.Id == usuario.Id)).Senha);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(endereco, new { nome = "Pessoa atualizada", logon = usuario.Logon, tipoUsuarioId = 33, senha = " nova senha HTTP " })).StatusCode);
        var atualizada = (await client.GetFromJsonAsync<UsuarioDTO>(endereco))!;
        Assert.Equal("QA Tester", atualizada.TipoUsuario);
        var busca = await client.GetFromJsonAsync<ResultadoPaginadoDTO<UsuarioDTO>>("/api/v1/usuarios?nome=Pessoa%20atualizada");
        Assert.Equal(usuario.Id, Assert.Single(busca!.Itens).Id);

        using var acesso = factory.CreateClient(new() { HandleCookies = true });
        await Token(acesso);
        Assert.Equal(HttpStatusCode.Unauthorized, (await acesso.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = usuario.Logon, senha = " senha inicial " })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await acesso.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = usuario.Logon, senha = " nova senha HTTP " })).StatusCode);
        Assert.Equal(usuario.Id, (await acesso.GetFromJsonAsync<UsuarioSessaoDTO>("/api/v1/autenticacao/sessao"))!.Id);
        await Token(acesso);
        Assert.Equal(HttpStatusCode.Forbidden, (await acesso.DeleteAsync(endereco)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(endereco)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(endereco)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await acesso.GetAsync("/api/v1/autenticacao/sessao")).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AlterarProprioPerfilOuExcluirProprioCadastroAtualizaAcesso(bool excluir)
    {
        await using var banco = await BancoTeste.CriarAsync();
        await PrepararSenha(banco, 404);
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "lead", senha = Senha })).EnsureSuccessStatusCode();
        await Token(client);
        if (excluir)
        {
            Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync("/api/v1/usuarios/404")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/autenticacao/sessao")).StatusCode);
        }
        else
        {
            Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync("/api/v1/usuarios/404", new { nome = "Novo nome", logon = "lead", tipoUsuarioId = 22 })).StatusCode);
            var sessao = (await client.GetFromJsonAsync<UsuarioSessaoDTO>("/api/v1/autenticacao/sessao"))!;
            Assert.Equal("Novo nome", sessao.Nome);
            Assert.False(sessao.EhTechLead);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/usuarios")).StatusCode);
        }
    }

    [Fact]
    public async Task TechLeadRecebe403AoAvancarOuDevolverMasPodeCancelarPelaApi()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await PrepararSenha(banco, 404);
        await using (var context = banco.CreateDbContext())
        {
            var atividade = await context.Atividades.SingleAsync();
            atividade.Etapa = EtapaAtividade.QATester;
            atividade.Status = StatusAtividade.Executando;
            atividade.UsuarioResponsavelId = 303;
            context.Execucoes.Add(new() { AtividadeId = 8, UsuarioId = 303, Etapa = EtapaAtividade.QATester, DataInicio = new(2026, 10, 19, 10, 0, 0) });
            await context.SaveChangesAsync();
        }
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await Token(client);
        (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "lead", senha = Senha })).EnsureSuccessStatusCode();
        await Token(client);
        var versao = new { statusAtual = 3, etapaAtual = 3, usuarioResponsavelAtualId = 303 };
        var dados = new { nome = "Atividade de teste", projetoId = 7, descricaoHtml = "<p>Requisitos</p>", versao };
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/atividades/8/avancar-etapa", dados)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/atividades/8/devolver-desenvolvedor", dados)).StatusCode);
        await using (var context = banco.CreateDbContext()) Assert.Null((await context.Execucoes.SingleAsync()).DataFim);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/v1/atividades/8/cancelar", versao)).StatusCode);
        await using var final = banco.CreateDbContext();
        Assert.Equal(StatusAtividade.Cancelado, (await final.Atividades.SingleAsync()).Status);
        Assert.NotNull((await final.Execucoes.SingleAsync()).DataFim);
    }

    [Fact]
    public async Task LoginRecusaHashInvalidoLogonAmbiguoPerfilInvalidoELimitaTentativas()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var autenticacao = new JustDoTheWork.Application.Services.AutenticacaoService(new AutenticacaoRepository(banco), new SenhaService());
        Assert.Equal(ErroNegocio.NaoAutenticado, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => autenticacao.EntrarAsync(new() { Logon = "hist", Senha = Senha }))).Erro);
        var senhas = new SenhaService();
        Assert.False(senhas.Verificar(new string('é', 37), senhas.GerarHash(new string('é', 36))));
        await PrepararSenha(banco, 404);
        await using (var context = banco.CreateDbContext())
        {
            context.Usuarios.Add(new Usuario { Id = 606, Nome = "Duplicado", Logon = "lead", Senha = senhas.GerarHash(Senha), TipoUsuarioId = 44 });
            await context.SaveChangesAsync();
        }
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => autenticacao.EntrarAsync(new() { Logon = "lead", Senha = Senha }));
        await using var factory = CriarApi(banco);
        using var client = factory.CreateClient(new() { HandleCookies = true });
        await Token(client);
        for (var i = 0; i < 8; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "ausente", senha = "errada" })).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostAsJsonAsync("/api/v1/autenticacao/entrar", new { logon = "ausente", senha = "errada" })).StatusCode);
    }
}
