using System.Text;
using AngleSharp.Html.Parser;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using JustDoTheWork.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class ModelosEImpressaoTests
{
    private static DocumentoModeloService Documentos => new(new DocumentoDescricaoService());
    private static string Texto(string html) { using var doc = new HtmlParser().ParseDocument(html); return doc.Body!.TextContent; }

    [Fact]
    public async Task CrudFiltraNomeAtivoETipoRealSemCarregarConteudoNaGrid()
    {
        await using var banco = await BancoTeste.CriarAsync();
        var controller = banco.ServicoModelos;
        var id = await controller.IncluirAsync(new() { Descricao = "  Modelo Equipe  ", TipoModeloId = 77, TextoHtml = "<h1>Execuções</h1><p>{{Atividade.Nome}}</p>" });
        await controller.IncluirAsync(new() { Descricao = "Modelo inativo", TipoModeloId = 77, Ativo = false });
        await controller.IncluirAsync(new() { Descricao = "Outro documento", TipoModeloId = 88 });
        Assert.Equal(3, (await controller.PesquisarAsync(new())).Total);
        var ativos = await controller.PesquisarAsync(new() { Nome = "Equipe", Ativo = true, TipoModeloId = 77 });
        Assert.Equal(id, Assert.Single(ativos.Itens).Id);
        Assert.Equal(1, (await controller.PesquisarAsync(new() { Ativo = false })).Total);
        Assert.Equal(1, (await controller.PesquisarAsync(new() { TipoModeloId = 88 })).Total);
        Assert.Equal(2, (await controller.PesquisarAsync(new() { Nome = "Modelo", TamanhoPagina = 1, Pagina = 2 })).Total);
        Assert.DoesNotContain("Texto", System.Text.Json.JsonSerializer.Serialize(ativos));
        var modelo = await controller.BuscarPorIdAsync(id);
        Assert.True(modelo.DocumentoValido); Assert.NotNull(modelo.Texto); Assert.Equal("Modelo Equipe", modelo.Descricao);
        Assert.Contains("{{Atividade.Nome}}", modelo.Documento!.Html);
        var bytes = modelo.Texto;
        await controller.EditarAsync(id, new() { Descricao = "Renomeado", TipoModeloId = 77, Ativo = false, Texto = bytes, Revisao = modelo.Revisao });
        var editado = await controller.BuscarPorIdAsync(id);
        Assert.Equal(bytes, editado.Texto); Assert.NotEqual(modelo.Revisao, editado.Revisao); Assert.False(editado.Ativo);
        Assert.Equal(ErroNegocio.Conflito, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.ExcluirAsync(id, new() { Revisao = modelo.Revisao }))).Erro);
        await controller.ExcluirAsync(id, new() { Revisao = editado.Revisao });
        Assert.Equal(ErroNegocio.NaoEncontrado, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => controller.BuscarPorIdAsync(id))).Erro);
    }

    [Theory]
    [InlineData("", 77)] [InlineData(" ", 77)] [InlineData("Nome", 0)] [InlineData("Nome", 999)]
    public async Task CadastroValidaNomeETipo(string nome, int tipo)
    {
        await using var banco = await BancoTeste.CriarAsync();
        Assert.Equal(ErroNegocio.Validacao, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ServicoModelos.IncluirAsync(new() { Descricao = nome, TipoModeloId = tipo }))).Erro);
    }

    [Theory]
    [InlineData(202, FluxoAtividade.Desenvolvedor)] [InlineData(303, FluxoAtividade.QATester)]
    public async Task OperacionaisNaoConsultamNemAlteramModelosNemImprimem(int id, string tipo)
    {
        await using var banco = await BancoTeste.CriarAsync(); banco.Atual.Sessao = BancoTeste.Sessao(id, tipo);
        foreach (var operacao in new Func<Task>[] {
            async () => { await banco.ServicoModelos.PesquisarAsync(new()); },
            async () => { await banco.ServicoModelos.TiposAsync(); },
            async () => { await banco.ServicoModelos.CamposAsync(); },
            async () => { await banco.ServicoModelos.BuscarPorIdAsync(1); },
            async () => { await banco.ServicoModelos.IncluirAsync(new() { Descricao = "Proibido", TipoModeloId = 77 }); },
            async () => { await banco.ServicoRelatorios.ModelosAsync(); },
            async () => { await banco.ServicoRelatorios.PrepararAsync(new() { ExecucaoIds = [1] }); },
        }) Assert.Equal(ErroNegocio.AcessoNegado, (await Assert.ThrowsAsync<ExcecaoNegocio>(operacao)).Erro);
    }

    [Fact]
    public async Task CamposDoEditorViraramMergeFieldsReaisEPreservamFormatacao()
    {
        var bytes = await Documentos.CriarAsync("<h1 style=\"text-align:center\">Relatório</h1><p><strong>{{Atividade.</strong><em>Nome}}</em> / {{Projeto.Nome}} / {{Execucao.Id}}</p><ol><li>Um</li><li>Dois</li></ol>");
        using var stream = new MemoryStream(bytes!); using var doc = WordprocessingDocument.Open(stream, false);
        Assert.Equal(3, doc.MainDocumentPart!.Document!.Descendants<SimpleField>().Count());
        var errosDocumento = new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(doc).ToArray();
        Assert.True(errosDocumento.Length == 0, string.Join("\n", errosDocumento.Select(e => $"{e.Description}: {e.Path?.XPath}")));
        var resultado = Documentos.Ler(bytes!, new Dictionary<string, string> { ["Atividade.Nome"] = "A < B & C", ["Projeto.Nome"] = "Projeto X", ["Execucao.Id"] = "42" });
        Assert.Contains("<strong>", resultado.Html); Assert.Contains("<ol>", resultado.Html);
        Assert.Equal("RelatórioA < B & C / Projeto X / 42UmDois", Texto(resultado.Html));
    }

    [Fact]
    public async Task ValoresNaoSaoHtmlNemNovosCamposEHtmlAntigoNaoSobrepoeEdicaoDesktop()
    {
        var bytes = await Documentos.CriarAsync("<p>{{Atividade.Nome}} — {{Projeto.Nome}}</p><script>alert(1)</script>");
        var preenchido = Documentos.Ler(bytes!, new Dictionary<string, string> { ["Atividade.Nome"] = "<img src=x onerror=alert(1)> {{Projeto.Nome}}", ["Projeto.Nome"] = "Projeto" });
        Assert.DoesNotContain("<img", preenchido.Html); Assert.DoesNotContain("<script", preenchido.Html);
        Assert.Contains("{{Projeto.Nome}}", Texto(preenchido.Html));
        using var stream = new MemoryStream(); stream.Write(bytes!);
        using (var doc = WordprocessingDocument.Open(stream, true))
        { doc.MainDocumentPart!.Document!.Body!.Append(new Paragraph(new Run(new Text("Edição feita no desktop")))); doc.MainDocumentPart.Document.Save(); }
        Assert.Contains("Edição feita no desktop", Texto(Documentos.Ler(stream.ToArray()).Html));
    }

    [Fact]
    public void CamposComplexosFragmentadosCabecalhoERodapeSaoPreenchidosSemExibirMarcadores()
    {
        var bytes = ModeloWord();
        var valores = new Dictionary<string, string> { ["Atividade.Nome"] = "Atividade A", ["Projeto.Nome"] = "Projeto A", ["Usuario.Nome"] = "Emissor A" };
        var documento = Documentos.Ler(bytes, valores);
        Assert.Contains("Atividade A", Texto(documento.Html)); Assert.DoesNotContain("resultado antigo", Texto(documento.Html));
        Assert.Contains("Projeto A", Texto(documento.Cabecalho)); Assert.Contains("Emissor A", Texto(documento.Rodape));
        Assert.InRange(documento.Pagina.LarguraMm, 209.9, 210.1); Assert.DoesNotContain("{{", documento.Html + documento.Cabecalho + documento.Rodape);
    }

    [Theory]
    [InlineData("Usuario.Senha")] [InlineData("Tabela.Inexistente")]
    public async Task CamposNaoPermitidosSaoRejeitados(string campo)
    { Assert.Equal(ErroNegocio.Validacao, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => Documentos.CriarAsync("<p>{{" + campo + "}}</p>"))).Erro); }

    [Fact]
    public async Task ImpressaoValidaModeloAtivoTipoConteudoESelecao()
    {
        await using var banco = await BancoTeste.CriarAsync();
        async Task Falha(string trecho, params int[] ids)
        { Assert.Contains(trecho, (await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ServicoRelatorios.PrepararAsync(new() { ExecucaoIds = ids }))).Message); }
        await Falha("Nenhum modelo ativo", 1);
        var id = await banco.ServicoModelos.IncluirAsync(new() { Descricao = "Inativo", TipoModeloId = 77, Ativo = false });
        await banco.ServicoModelos.IncluirAsync(new() { Descricao = "Tipo errado", TipoModeloId = 88 });
        Assert.Empty(await banco.ServicoRelatorios.ModelosAsync()); await Falha("Nenhum modelo ativo", 1);
        var modelo = await banco.ServicoModelos.BuscarPorIdAsync(id);
        await banco.ServicoModelos.EditarAsync(id, new() { Descricao = modelo.Descricao, TipoModeloId = 77, Ativo = true, Revisao = modelo.Revisao });
        await AdicionarExecucoes(banco);
        await Falha("não possui conteúdo", 21);
        modelo = await banco.ServicoModelos.BuscarPorIdAsync(id);
        await banco.ServicoModelos.EditarAsync(id, new() { Descricao = modelo.Descricao, TipoModeloId = 77, Ativo = true, Revisao = modelo.Revisao, TextoHtml = "<p>{{Execucao.Id}}</p>" });
        await Falha("não estão mais disponíveis", 21, 999);
        await Falha("Selecione execuções válidas", -1);
        await banco.ServicoModelos.IncluirAsync(new() { Descricao = "Outro ativo", TipoModeloId = 77 });
        await Falha("mais de um modelo", 21);
        Assert.Single((await banco.ServicoRelatorios.PrepararAsync(new() { ExecucaoIds = [21], ModeloId = id })).Registros);
    }

    [Fact]
    public async Task ImpressaoLeDocumentoLegadoSomenteQuandoOModeloUsaADescricao()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await AdicionarExecucoes(banco);
        await using (var context = banco.CreateDbContext())
        {
            (await context.Atividades.SingleAsync()).Descricao = [1, 2, 3];
            await context.SaveChangesAsync();
        }

        var modelos = banco.ServicoModelos;
        var semDescricao = await modelos.IncluirAsync(new() { Descricao = "Execução", TipoModeloId = 77, TextoHtml = "<p>Execução {{Execucao.Id}}</p>" });
        var comDescricao = await modelos.IncluirAsync(new() { Descricao = "Requisitos", TipoModeloId = 77, TextoHtml = "<p><strong>{{Atividade.</strong><em>Descricao}}</em></p>" });

        var impressao = await banco.ServicoRelatorios.PrepararAsync(new() { ExecucaoIds = [21], ModeloId = semDescricao });
        Assert.Equal("Execução 21", Texto(Assert.Single(impressao.Registros).Html));
        var erro = await Assert.ThrowsAsync<ExcecaoNegocio>(() => banco.ServicoRelatorios.PrepararAsync(new() { ExecucaoIds = [21], ModeloId = comDescricao }));
        Assert.Contains("descrição da atividade 8", erro.Message);
    }

    [Fact]
    public async Task ImpressaoPreservaOrdemDoLoteAutorEmissorHorarioUnicoETextosRecursivos()
    {
        await using var banco = await BancoTeste.CriarAsync(); await AdicionarExecucoes(banco);
        banco.Atual.Sessao = BancoTeste.Sessao(404, FluxoAtividade.TechLead);
        await using (var context = banco.CreateDbContext())
        {
            (await context.Atividades.SingleAsync()).Descricao = await Documentos.CriarAsync("<p>Descrição {{Projeto.Nome}} {{Atividade.Descricao}}</p>");
            await context.SaveChangesAsync();
        }
        await banco.ServicoModelos.IncluirAsync(new() { Descricao = "Relatório", TipoModeloId = 77, TextoHtml = "<p>{{Execucao.Id}} | {{Execucao.Usuario}} | {{Usuario.Nome}} | {{Comum.DataHora}} | {{Comum.DataPorExtenso}} | {{Atividade.Descricao}} | {{ModeloRelatorio.Texto}}</p>" });
        var impressao = await banco.ServicoRelatorios.PrepararAsync(new() { ExecucaoIds = [22, 21, 22] });
        Assert.Equal(2, impressao.Registros.Count);
        var primeiro = Texto(impressao.Registros[0].Html); var segundo = Texto(impressao.Registros[1].Html);
        Assert.StartsWith("22 | QA | Tech Lead", primeiro); Assert.StartsWith("21 | Desenvolvedor | Tech Lead", segundo);
        foreach (var texto in new[] { primeiro, segundo })
        {
            Assert.Contains("19/10/2026 12:00:00", texto); Assert.Contains("19 de outubro de 2026", texto);
            Assert.Contains("Descrição Projeto de teste", texto); Assert.DoesNotContain("{{", texto); Assert.DoesNotContain("hash-teste", texto);
        }
    }

    private static async Task AdicionarExecucoes(BancoTeste banco)
    {
        await using var context = banco.CreateDbContext();
        context.Execucoes.AddRange(new Execucao { Id = 21, AtividadeId = 8, UsuarioId = 202, Etapa = EtapaAtividade.Desenvolvedor, DataInicio = new(2026, 10, 19, 8, 0, 0), DataFim = new(2026, 10, 19, 9, 0, 0) },
            new Execucao { Id = 22, AtividadeId = 8, UsuarioId = 303, Etapa = EtapaAtividade.QATester, DataInicio = new(2026, 10, 19, 10, 0, 0) });
        await context.SaveChangesAsync();
    }
    internal static byte[] ModeloWord()
    {
        using var stream = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var parte = doc.AddMainDocumentPart(); parte.Document = new Document(new Body());
            var cabecalho = parte.AddNewPart<HeaderPart>(); cabecalho.Header = new Header(new Paragraph(new SimpleField(new Run(new Text("projeto antigo"))) { Instruction = " MERGEFIELD \"Projeto.Nome\" " }));
            var rodape = parte.AddNewPart<FooterPart>(); rodape.Footer = new Footer(new Paragraph(new SimpleField(new Run(new Text("usuário antigo"))) { Instruction = " MERGEFIELD Usuario.Nome " }));
            parte.Document.Body!.Append(new Paragraph(new Run(new FieldChar { FieldCharType = FieldCharValues.Begin }),
                new Run(new FieldCode(" MERGE")), new Run(new FieldCode("FIELD \"Atividade.Nome\" \\* MERGEFORMAT ")),
                new Run(new FieldChar { FieldCharType = FieldCharValues.Separate }), new Run(new Text("resultado antigo")), new Run(new FieldChar { FieldCharType = FieldCharValues.End })),
                new SectionProperties(new HeaderReference { Id = parte.GetIdOfPart(cabecalho), Type = HeaderFooterValues.Default }, new FooterReference { Id = parte.GetIdOfPart(rodape), Type = HeaderFooterValues.Default }, new PageSize { Width = 11906, Height = 16838 }, new PageMargin { Top = 1134, Bottom = 1134, Left = 1134, Right = 1134, Header = 720, Footer = 720, Gutter = 0 }));
            parte.Document.Save();
        }
        return stream.ToArray();
    }
}
