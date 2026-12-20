using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using JustDoTheWork.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class DescricaoEEdicaoTests
{
    [Fact]
    public async Task NomeEProjetoSaoObrigatoriosMasDescricaoNaoNaInclusaoENaEdicao()
    {
        await using var banco = await BancoTeste.CriarAsync();
        foreach (var dados in new[] { new CriarAtividadeDTO { Nome = " ", ProjetoId = 7 }, new CriarAtividadeDTO { Nome = "Nome", ProjetoId = 0 } })
            await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ServicoAtividades.InclusaoAsync(dados));
        var id = await banco.ServicoAtividades.InclusaoAsync(new() { Nome = "Só nome e projeto", ProjetoId = 7 });
        var atividade = await banco.ServicoAtividades.BuscarPorIdAsync(id);
        Assert.Null(atividade.Descricao);
        Assert.Equal(101, atividade.UsuarioResponsavelId);
        await banco.ServicoAtividades.EdicaoAsync(id, new() { Nome = "Editada sem descrição", ProjetoId = 7, Versao = Versao(atividade) });
        Assert.Null((await banco.ServicoAtividades.BuscarPorIdAsync(id)).Descricao);
        await banco.ServicoAtividades.ExclusaoAsync(id, Versao(await banco.ServicoAtividades.BuscarPorIdAsync(id)));
    }

    [Fact]
    public async Task TechLeadPodeIncluirSemResponsavelEVincularHistoriadorDepois()
    {
        await using var banco = await BancoTeste.CriarAsync();
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        var id = await banco.ServicoAtividades.InclusaoAsync(new() { Nome = "Para vincular depois", ProjetoId = 7 });
        var atividade = await banco.ServicoAtividades.BuscarPorIdAsync(id);
        Assert.Null(atividade.UsuarioResponsavelId);
        await banco.ServicoAtividades.EdicaoAsync(id, new() { Nome = "Tech Lead pode editar", ProjetoId = 7, Versao = Versao(atividade) });
        atividade = await banco.ServicoAtividades.BuscarPorIdAsync(id);
        Assert.Equal("Tech Lead pode editar", atividade.Nome);
        await banco.ServicoAtividades.VincularResponsavelAsync(id, new() { StatusAtual = atividade.Status, EtapaAtual = atividade.Etapa, UsuarioResponsavelAtualId = null, Revisao = atividade.Revisao, UsuarioResponsavelId = 101 });
        Assert.Equal(101, (await banco.ServicoAtividades.BuscarPorIdAsync(id)).UsuarioResponsavelId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<p><br></p>")]
    [InlineData("<p>&nbsp;\u200B</p>")]
    [InlineData("<script>alert(1)</script>")]
    public async Task AvancoRecusaDescricaoSemConteudo(string? descricao)
    {
        await using var banco = await BancoTeste.CriarAsync();
        await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ServicoAtividades.AvancarAtividadeAsync(8,
            new() { Nome = "Atividade de teste", ProjetoId = 7, DescricaoHtml = descricao, UsuarioDestinoId = 202, Versao = BancoTeste.Versao(new() { Status = StatusAtividade.Pendente, Etapa = EtapaAtividade.Historiador, UsuarioResponsavelId = 101 }) }));
        Assert.Equal(EtapaAtividade.Historiador, (await banco.LerAsync()).Etapa);
    }

    [Fact]
    public async Task EditorGeraDocxValidoComFormatacaoETabelaEPreservaOriginalNaEdicaoDeNome()
    {
        const string html = "<h1>Requisitos</h1><p style=\"text-align:center\"><strong>Texto</strong> <u>sublinhado</u><span style=\"font-size:18pt;color:#234567;font-family:Arial\"> formatado</span></p><ul><li><p>Primeiro</p></li></ul><table><tr><th>Etapa</th><th>Responsável</th></tr><tr><td>Desenvolvimento</td><td>Usuário</td></tr></table>";
        var documentos = new DocumentoDescricaoService();
        var bytes = (await documentos.CriarAsync(html))!;
        Assert.True(DocumentoDescricaoService.TemConteudo(bytes));
        using (var stream = new MemoryStream(bytes))
        using (var docx = WordprocessingDocument.Open(stream, false))
        {
            var erros = new OpenXmlValidator(FileFormatVersions.Office2021).Validate(docx).ToList();
            Assert.True(erros.Count == 0, string.Join("\n", erros.Select(erro => erro.Description)));
            Assert.Contains("Requisitos", docx.MainDocumentPart!.Document!.InnerText);
            Assert.Contains("234567", docx.MainDocumentPart.Document.OuterXml);
            Assert.Contains("w:tbl", docx.MainDocumentPart.Document.OuterXml);
        }
        Assert.Contains("font-size:18pt", documentos.LerHtml(bytes));
        await using var banco = await BancoTeste.CriarAsync();
        var id = await banco.ServicoAtividades.InclusaoAsync(new() { Nome = "Documento", ProjetoId = 7, DescricaoHtml = html });
        var original = await banco.ServicoAtividades.BuscarPorIdAsync(id);
        await banco.ServicoAtividades.EdicaoAsync(id, new() { Nome = "Apenas nome", ProjetoId = 7, Descricao = original.Descricao, Versao = Versao(original) });
        Assert.Equal(original.Descricao, (await banco.ServicoAtividades.BuscarPorIdAsync(id)).Descricao);
    }

    [Fact]
    public async Task EditarNomePreservaDocumentoLegadoAcimaDoLimiteDeEnvio()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var bytes = new byte[10 * 1024 * 1024 + 1];
        bytes[^1] = 7;
        await using (var context = banco.CreateDbContext())
        {
            (await context.Atividades.SingleAsync()).Descricao = bytes;
            await context.SaveChangesAsync();
        }

        var versao = BancoTeste.Versao(await banco.LerAsync());
        var servico = banco.ServicoAtividades;
        await servico.EdicaoAsync(8, new() { Nome = "Novo nome", ProjetoId = 7, Versao = versao, PreservarDescricao = true });

        var atividade = await banco.LerAsync();
        Assert.Equal("Novo nome", atividade.Nome);
        Assert.Equal(bytes, atividade.Descricao);
    }

    [Fact]
    public async Task AvancoValidaDocumentoArmazenadoEConservaOsBytesQuandoPreservado()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var servico = banco.ServicoAtividades;
        var dados = new AvancarAtividadeDTO
        {
            Nome = "Atividade de teste", ProjetoId = 7, UsuarioDestinoId = 202, PreservarDescricao = true,
            Versao = BancoTeste.Versao(await banco.LerAsync()),
        };
        Assert.Equal(ErroNegocio.Validacao, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => servico.AvancarAtividadeAsync(8, dados))).Erro);
        await servico.EdicaoAsync(8, new() { Nome = dados.Nome, ProjetoId = 7, Versao = dados.Versao, DescricaoHtml = "<p>Requisitos</p>" });
        var original = await banco.LerAsync();
        dados.Versao = BancoTeste.Versao(original);

        await servico.AvancarAtividadeAsync(8, dados);

        var atividade = await banco.LerAsync();
        Assert.Equal(EtapaAtividade.Desenvolvedor, atividade.Etapa);
        Assert.Equal(original.Descricao, atividade.Descricao);
    }

    [Fact]
    public async Task EditorRemoveScriptsRecursosExternosEEstilosPerigosos()
    {
        var html = DocumentoDescricaoService.LimparHtml("<p onclick='alert(1)' style='color:#123456;background-image:url(http://127.0.0.1/privado)'>Conteúdo</p><script>x</script><img src='http://127.0.0.1/segredo'><img src='file:///C:/segredo'><a href='javascript:alert(1)'>link</a>");
        Assert.DoesNotContain("onclick", html);
        Assert.DoesNotContain("script", html);
        Assert.DoesNotContain("127.0.0.1", html);
        Assert.DoesNotContain("file:", html);
        Assert.DoesNotContain("javascript:", html);
        Assert.Contains("#123456", html);
        Assert.True(DocumentoDescricaoService.TemConteudo(await new DocumentoDescricaoService().CriarAsync(html)));
        Assert.False(DocumentoDescricaoService.TemConteudo([1, 2, 3]));
        Assert.False(DocumentoDescricaoService.PodeAbrir([1, 2, 3]));
    }

    [Fact]
    public async Task RevisaoProtegeEdicoesSimultaneasDoNomeEDocumento()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var original = await banco.ServicoAtividades.BuscarPorIdAsync(8);
        await banco.ServicoAtividades.EdicaoAsync(8, new() { Nome = "Primeira edição", ProjetoId = 7, DescricaoHtml = "<p>Conteúdo novo</p>", Versao = Versao(original) });
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ServicoAtividades.EdicaoAsync(8, new() { Nome = "Edição antiga", ProjetoId = 7, Versao = Versao(original) }));
        Assert.Equal(ErroNegocio.Conflito, erro.Erro);
        Assert.Equal("Primeira edição", (await banco.LerAsync()).Nome);
    }

    [Theory]
    [InlineData(StatusAtividade.Analise)]
    [InlineData(StatusAtividade.Pendente)]
    public async Task ExcluirSomenteAnaliseOuPendenteSemExecucoes(StatusAtividade status)
    {
        await using var banco = await BancoTeste.CriarAsync();
        await using (var contexto = banco.CreateDbContext()) { (await contexto.Atividades.SingleAsync()).Status = status; await contexto.SaveChangesAsync(); }
        await banco.ServicoAtividades.ExclusaoAsync(8, Versao(await banco.ServicoAtividades.BuscarPorIdAsync(8)));
        await using var final = banco.CreateDbContext();
        Assert.Empty(await final.Atividades.ToListAsync());
    }

    [Theory]
    [InlineData(StatusAtividade.Analise, EtapaAtividade.Historiador)]
    [InlineData(StatusAtividade.Pendente, EtapaAtividade.Historiador)]
    [InlineData(StatusAtividade.Executando, EtapaAtividade.Historiador)]
    [InlineData(StatusAtividade.Pausado, EtapaAtividade.Historiador)]
    [InlineData(StatusAtividade.Analise, EtapaAtividade.Desenvolvedor)]
    [InlineData(StatusAtividade.Pendente, EtapaAtividade.Desenvolvedor)]
    [InlineData(StatusAtividade.Executando, EtapaAtividade.Desenvolvedor)]
    [InlineData(StatusAtividade.Pausado, EtapaAtividade.Desenvolvedor)]
    [InlineData(StatusAtividade.Analise, EtapaAtividade.QATester)]
    [InlineData(StatusAtividade.Pendente, EtapaAtividade.QATester)]
    [InlineData(StatusAtividade.Executando, EtapaAtividade.QATester)]
    [InlineData(StatusAtividade.Pausado, EtapaAtividade.QATester)]
    public async Task HistoriadorEditaAtividadeDeOutroResponsavelEmQualquerEtapaAberta(StatusAtividade status, EtapaAtividade etapa)
    {
        await using var banco = await BancoTeste.CriarAsync();
        var responsavelId = etapa == EtapaAtividade.Historiador ? 101 : etapa == EtapaAtividade.Desenvolvedor ? 202 : 303;
        await using (var contexto = banco.CreateDbContext())
        {
            var atividade = await contexto.Atividades.SingleAsync();
            atividade.Status = status;
            atividade.Etapa = etapa;
            atividade.UsuarioResponsavelId = responsavelId;
            await contexto.SaveChangesAsync();
        }
        banco.Atual.Sessao = BancoTeste.Sessao(505, FluxoAtividade.Historiador);
        var original = await banco.ServicoAtividades.BuscarPorIdAsync(8);
        await banco.ServicoAtividades.EdicaoAsync(8, new()
        {
            Nome = "Editada por outro historiador", ProjetoId = 7,
            DescricaoHtml = "<p>Requisitos revisados</p>", Versao = Versao(original),
        });
        var atualizada = await banco.ServicoAtividades.BuscarPorIdAsync(8);
        Assert.Equal("Editada por outro historiador", atualizada.Nome);
        Assert.Contains("Requisitos revisados", atualizada.DescricaoHtml);
        Assert.Equal(status, atualizada.Status);
        Assert.Equal(etapa, atualizada.Etapa);
        Assert.Equal(responsavelId, atualizada.UsuarioResponsavelId);
        await using var verificacao = banco.CreateDbContext();
        Assert.Empty(await verificacao.Execucoes.ToListAsync());
    }

    [Theory]
    [InlineData(FluxoAtividade.Desenvolvedor, 202, EtapaAtividade.Desenvolvedor, StatusAtividade.Pendente)]
    [InlineData(FluxoAtividade.Desenvolvedor, 202, EtapaAtividade.Desenvolvedor, StatusAtividade.Executando)]
    [InlineData(FluxoAtividade.Desenvolvedor, 202, EtapaAtividade.Desenvolvedor, StatusAtividade.Pausado)]
    [InlineData(FluxoAtividade.QATester, 303, EtapaAtividade.QATester, StatusAtividade.Pendente)]
    [InlineData(FluxoAtividade.QATester, 303, EtapaAtividade.QATester, StatusAtividade.Executando)]
    [InlineData(FluxoAtividade.QATester, 303, EtapaAtividade.QATester, StatusAtividade.Pausado)]
    public async Task EspecialistaEditaTarefaAcessivelSemAssumirNemMovimentar(string tipo, int usuarioId, EtapaAtividade etapa, StatusAtividade status)
    {
        await using var banco = await BancoTeste.CriarAsync();
        var responsavelId = status == StatusAtividade.Pendente ? 101 : usuarioId;
        await using (var contexto = banco.CreateDbContext())
        {
            var atividade = await contexto.Atividades.SingleAsync();
            atividade.Status = status;
            atividade.Etapa = etapa;
            atividade.UsuarioResponsavelId = responsavelId;
            await contexto.SaveChangesAsync();
        }
        banco.Atual.Sessao = BancoTeste.Sessao(usuarioId, tipo);
        var original = await banco.ServicoAtividades.BuscarPorIdAsync(8);
        await banco.ServicoAtividades.EdicaoAsync(8, new() { Nome = "Editada pelo especialista", ProjetoId = 7, Versao = Versao(original) });
        var atualizada = await banco.LerAsync();
        Assert.Equal("Editada pelo especialista", atualizada.Nome);
        Assert.Equal(status, atualizada.Status);
        Assert.Equal(etapa, atualizada.Etapa);
        Assert.Equal(responsavelId, atualizada.UsuarioResponsavelId);
        await using var verificacao = banco.CreateDbContext();
        Assert.Empty(await verificacao.Execucoes.ToListAsync());
    }

    [Theory]
    [InlineData(StatusAtividade.Cancelado, 101, FluxoAtividade.Historiador)]
    [InlineData(StatusAtividade.Cancelado, 505, FluxoAtividade.Historiador)]
    [InlineData(StatusAtividade.Cancelado, 404, FluxoAtividade.TechLead)]
    [InlineData(StatusAtividade.Finalizado, 101, FluxoAtividade.Historiador)]
    [InlineData(StatusAtividade.Finalizado, 505, FluxoAtividade.Historiador)]
    [InlineData(StatusAtividade.Finalizado, 404, FluxoAtividade.TechLead)]
    public async Task AtividadeEncerradaRecusaEdicaoInclusiveDoTechLead(StatusAtividade status, int usuarioId, string tipo)
    {
        await using var banco = await BancoTeste.CriarAsync();
        await using (var contexto = banco.CreateDbContext())
        {
            (await contexto.Atividades.SingleAsync()).Status = status;
            await contexto.SaveChangesAsync();
        }
        banco.Atual.Sessao = BancoTeste.Sessao(usuarioId, tipo);
        var original = await banco.ServicoAtividades.BuscarPorIdAsync(8);
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ServicoAtividades.EdicaoAsync(8,
            new() { Nome = "Não deve gravar", ProjetoId = 7, DescricaoHtml = "<p>Não deve substituir</p>", Versao = Versao(original) }));
        Assert.Equal(ErroNegocio.Validacao, erro.Erro);
        var atualizada = await banco.LerAsync();
        Assert.Equal(original.Nome, atualizada.Nome);
        Assert.Equal(original.Descricao, atualizada.Descricao);
        Assert.Equal(status, atualizada.Status);
    }

    private static VersaoAtividadeDTO Versao(AtividadeDTO atividade) => new()
    { StatusAtual = atividade.Status, EtapaAtual = atividade.Etapa, UsuarioResponsavelAtualId = atividade.UsuarioResponsavelId, Revisao = atividade.Revisao };
}
