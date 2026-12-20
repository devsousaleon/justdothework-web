using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using JustDoTheWork.Application.Abstractions.Documents;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Printing;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Infrastructure.Documents;

// Mantém o DOCX do desktop como fonte. O HTML é apenas a representação para edição/prévia Web.
public sealed class DocumentoModeloService(DocumentoDescricaoService descricoes) : IDocumentoModeloService
{
    public bool TemConteudo(byte[]? bytes) => DocumentoDescricaoService.TemConteudo(bytes);

    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Editor = "urn:justdothework:web:modelo:1";
    private static readonly Regex Token = new(@"\{\{\s*([\w.]+)\s*\}\}", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200));
    private static readonly Regex CampoWord = new("^\\s*MERGEFIELD\\s+(?:\"(?<nome>[^\"]+)\"|(?<nome>[^\\s\\\\]+))", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(200));
    private static readonly PaginaModeloDTO PaginaPadrao = new(210, 297, 20, 20, 20, 20);

    public async Task<byte[]?> CriarAsync(string html, CancellationToken ct = default)
    {
        var bytes = await descricoes.CriarAsync(html, ct);
        if (bytes is null) return null;
        using var stream = new MemoryStream(); stream.Write(bytes);
        using (var doc = WordprocessingDocument.Open(stream, true))
        {
            // Os tokens do editor passam a ser MERGEFIELD reais, reconhecidos também pelo desktop.
            foreach (var paragrafo in doc.MainDocumentPart!.Document!.Descendants<Paragraph>().ToArray())
                ConverterTokens(paragrafo);
            var principal = doc.MainDocumentPart!;
            principal.Document!.Save();
            var cache = principal.AddCustomXmlPart(CustomXmlPartType.CustomXml);
            var xml = new XElement(Editor + "modelo", new XAttribute("hash", Hash(principal)), DocumentoDescricaoService.LimparHtml(html));
            using var origem = new MemoryStream(Encoding.UTF8.GetBytes(xml.ToString())); cache.FeedData(origem);
        }
        var resultado = stream.ToArray();
        _ = Ler(resultado); // valida os campos antes de persistir
        return resultado;
    }

    private static void ConverterTokens(Paragraph paragrafo)
    {
        var textos = paragrafo.Descendants<Text>().ToArray();
        var texto = string.Concat(textos.Select(t => t.Text));
        foreach (Match match in Token.Matches(texto).Cast<Match>().Reverse())
        {
            var nome = match.Groups[1].Value; ValidarCampo(nome);
            var inicio = 0;
            foreach (var item in textos)
            {
                var fim = inicio + item.Text.Length;
                // Os deslocamentos originais são preservados ao processar os campos de trás para frente.
                if (match.Index >= inicio && match.Index < fim)
                {
                    var run = item.Ancestors<Run>().First();
                    var local = match.Index - inicio;
                    var antes = item.Text[..local];
                    var depois = match.Index + match.Length < fim ? item.Text[(match.Index + match.Length - inicio)..] : "";
                    item.Text = antes;
                    var campo = new SimpleField { Instruction = $" MERGEFIELD \"{nome}\" ", Dirty = true };
                    Run Trecho(string conteudo)
                    {
                        var novo = new Run();
                        if (run.RunProperties is { } estilo) novo.Append(estilo.CloneNode(true));
                        novo.Append(new Text(conteudo) { Space = SpaceProcessingModeValues.Preserve }); return novo;
                    }
                    campo.Append(Trecho("{{" + nome + "}}"));
                    run.InsertAfterSelf(campo);
                    if (depois.Length > 0) campo.InsertAfterSelf(Trecho(depois));
                }
                else if (inicio > match.Index && inicio < match.Index + match.Length)
                    item.Text = fim > match.Index + match.Length ? item.Text[(match.Index + match.Length - inicio)..] : "";
                inicio = fim;
            }
            // Recalcula os nós/deslocamentos para o próximo token anterior ao atual.
            textos = paragrafo.Descendants<Text>().ToArray();
        }
    }

    public DocumentoModeloDTO Ler(byte[] bytes, IReadOnlyDictionary<string, string>? valores = null)
    {
        if (!DocumentoDescricaoService.PodeAbrir(bytes)) throw Invalido("O conteúdo do modelo não é um documento Word válido. Abra o cadastro e atualize o conteúdo antes de imprimir.");
        try
        {
            using var stream = new MemoryStream(bytes, false);
            using var doc = WordprocessingDocument.Open(stream, false, new OpenSettings { MaxCharactersInPart = 8 * 1024 * 1024 });
            var parte = doc.MainDocumentPart!;
            var principal = XElement.Parse(parte.Document!.OuterXml);
            var corpo = principal.Element(W + "body")!;
            var secoes = corpo.Descendants(W + "sectPr").ToArray();
            var secao = secoes.LastOrDefault();
            var pagina = Pagina(secao);
            if (secoes.Any(s => Pagina(s) != pagina)) throw Invalido("Este modelo usa tamanhos de página diferentes. Utilize um único tamanho de página no modelo Web.");
            NormalizarCampos(principal, valores);
            var estilos = parte.StyleDefinitionsPart is null ? null : XElement.Parse(parte.StyleDefinitionsPart.Styles!.OuterXml);
            string RenderParte(OpenXmlPart? origem)
            {
                if (origem?.RootElement is null) return "";
                var xml = XElement.Parse(origem.RootElement.OuterXml); NormalizarCampos(xml, valores);
                return Renderizar(xml, origem, estilos);
            }
            // A mesma área é repetida em cada registro, sem herdar cabeçalhos do registro anterior.
            var cabecalhoId = secao?.Elements(W + "headerReference").FirstOrDefault(e => A(e, "type") == "default")?.Attribute(R + "id")?.Value;
            var rodapeId = secao?.Elements(W + "footerReference").FirstOrDefault(e => A(e, "type") == "default")?.Attribute(R + "id")?.Value;
            if (secoes.SelectMany(s => s.Elements()).Any(e => (e.Name == W + "headerReference" || e.Name == W + "footerReference") && A(e, "type") is "first" or "even"))
                throw Invalido("O modelo possui cabeçalhos de primeira página ou páginas pares. Use um cabeçalho e rodapé padrão para a impressão Web.");
            var html = LerHtmlEditor(parte);
            return new(html is null ? Renderizar(corpo, parte, estilos) : PreencherHtml(html, valores), RenderParte(cabecalhoId is null ? null : parte.GetPartById(cabecalhoId)),
                RenderParte(rodapeId is null ? null : parte.GetPartById(rodapeId)), pagina);
        }
        catch (ExcecaoNegocio) { throw; }
        catch (Exception erro) when (erro is InvalidDataException or OpenXmlPackageException or System.Xml.XmlException or ArgumentException or InvalidOperationException or IOException or KeyNotFoundException)
        { throw Invalido("Não foi possível interpretar o conteúdo do modelo. Confira o documento no cadastro antes de imprimir."); }
    }

    private static void NormalizarCampos(XElement raiz, IReadOnlyDictionary<string, string>? valores)
    {
        string Resolver(string instrucao)
        {
            var match = CampoWord.Match(instrucao);
            if (!match.Success) throw Invalido($"O modelo contém um campo Word não suportado: {instrucao.Trim()[..Math.Min(80, instrucao.Trim().Length)]}. Use os campos disponíveis no editor.");
            var nome = match.Groups["nome"].Value.Trim(); ValidarCampo(nome);
            return "{{" + nome + "}}";
        }
        foreach (var simples in raiz.Descendants(W + "fldSimple").ToArray())
            simples.ReplaceWith(new XElement(W + "r", simples.Descendants(W + "rPr").FirstOrDefault(), new XElement(W + "t", Resolver(A(simples, "instr")))));
        // MERGEFIELD de Word/DevExpress pode ocupar vários runs, inclusive instruções fragmentadas.
        var profundidade = 0; var instrucao = ""; XElement? primeiro = null; var apagar = new List<XElement>();
        foreach (var run in raiz.Descendants(W + "r").ToArray())
        {
            var tipo = run.Element(W + "fldChar")?.Attribute(W + "fldCharType")?.Value;
            if (tipo == "begin")
            {
                if (profundidade++ == 0) { primeiro = run; instrucao = ""; apagar.Clear(); }
            }
            if (profundidade == 0) continue;
            apagar.Add(run);
            instrucao += string.Concat(run.Elements(W + "instrText").Select(t => t.Value));
            if (tipo != "end") continue;
            if (--profundidade != 0) continue;
            var texto = Resolver(instrucao);
            primeiro!.AddBeforeSelf(new XElement(W + "r", primeiro.Element(W + "rPr"), new XElement(W + "t", texto)));
            foreach (var item in apagar) item.Remove();
        }
        if (profundidade != 0) throw Invalido("O modelo contém um campo Word incompleto.");
        // Também aceita tokens escritos diretamente em documentos externos.
        if (valores is not null)
        {
            foreach (var p in raiz.Descendants(W + "p"))
            {
                var nos = p.Descendants(W + "t").ToArray(); var original = string.Concat(nos.Select(n => n.Value));
                var offsets = new List<(XElement No, int Inicio, int Fim)>(); var pos = 0;
                foreach (var no in nos) { offsets.Add((no, pos, pos + no.Value.Length)); pos += no.Value.Length; }
                foreach (Match m in Token.Matches(original).Cast<Match>().Reverse())
                {
                    ValidarCampo(m.Groups[1].Value); var valor = valores.GetValueOrDefault(m.Groups[1].Value) ?? "";
                    foreach (var (no, inicio, fim) in offsets)
                    {
                        if (inicio <= m.Index && fim > m.Index) no.Value = no.Value[..(m.Index - inicio)] + valor + (fim >= m.Index + m.Length ? no.Value[(m.Index + m.Length - inicio)..] : "");
                        else if (inicio > m.Index && inicio < m.Index + m.Length) no.Value = fim > m.Index + m.Length ? no.Value[(m.Index + m.Length - inicio)..] : "";
                    }
                }
            }
        }
        else foreach (var p in raiz.Descendants(W + "p")) foreach (Match m in Token.Matches(string.Concat(p.Descendants(W + "t").Select(t => t.Value)))) ValidarCampo(m.Groups[1].Value);
    }

    private static string Renderizar(XElement raiz, OpenXmlPart parte, XElement? estilos)
    {
        var porId = estilos?.Elements(W + "style").Where(s => s.Attribute(W + "styleId") is not null).ToDictionary(s => A(s, "styleId")) ?? [];
        IEnumerable<XElement> Herdados(string id, string propriedade)
        {
            var vistos = new HashSet<string>(); var lista = new List<XElement>();
            while (porId.TryGetValue(id, out var estilo) && vistos.Add(id)) { if (estilo.Element(W + propriedade) is { } p) lista.Insert(0, p); id = A(estilo.Element(W + "basedOn"), "val"); }
            return lista;
        }
        string Estilo(IEnumerable<XElement> propriedades)
        {
            var css = new Dictionary<string, string>();
            foreach (var pr in propriedades)
            {
                void Cor(string tag, string attr, string chave) { var valor = A(pr.Element(W + tag), attr); if (Regex.IsMatch(valor, "^[0-9a-fA-F]{6}$")) css[chave] = "#" + valor; }
                void Toggle(string tag, string chave, string valor) { if (pr.Element(W + tag) is { } el) css[chave] = A(el, "val") is "0" or "false" or "none" ? "normal" : valor; }
                Toggle("b", "font-weight", "bold"); Toggle("i", "font-style", "italic"); Toggle("u", "text-decoration", "underline"); Toggle("strike", "text-decoration", "line-through");
                Cor("color", "val", "color"); Cor("shd", "fill", "background-color");
                var fonte = A(pr.Element(W + "rFonts"), "ascii"); if (fonte.Length > 0 && fonte.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-')) css["font-family"] = fonte;
                var realce = A(pr.Element(W + "highlight"), "val"); if (realce is "yellow" or "green" or "cyan" or "magenta" or "blue" or "red") css["background-color"] = realce;
                if (double.TryParse(A(pr.Element(W + "sz"), "val"), out var tamanho) && tamanho is >= 8 and <= 192) css["font-size"] = N(tamanho / 2) + "pt";
                var alinhamento = A(pr.Element(W + "jc"), "val"); if (alinhamento is "left" or "right" or "center" or "both") css["text-align"] = alinhamento == "both" ? "justify" : alinhamento;
                var espaco = pr.Element(W + "spacing");
                foreach (var (attr, regra) in new[] { ("before", "margin-top"), ("after", "margin-bottom") })
                    if (double.TryParse(A(espaco, attr), out var twips) && twips is >= 0 and <= 10000) css[regra] = N(twips / 20) + "pt";
                var nivel = A(pr.Element(W + "vertAlign"), "val"); if (nivel is "superscript" or "subscript") { css["vertical-align"] = nivel == "superscript" ? "super" : "sub"; css["font-size"] = "smaller"; }
            }
            return string.Join(';', css.Select(c => c.Key + ":" + c.Value));
        }
        string Render(XElement elemento)
        {
            var nome = elemento.Name.LocalName;
            if (nome is "sectPr" or "pPr" or "rPr" or "tblPr" or "tcPr" or "trPr" or "tblGrid" or "del" or "instrText") return "";
            if (nome == "t") return H(elemento.Value).Replace("\n", "<br>");
            if (nome == "tab") return "&#8195;";
            if (nome is "br" or "cr") return A(elemento, "type") == "page" ? "<hr class=\"quebra-pagina\">" : "<br>";
            if (nome == "drawing" || nome == "pict")
            {
                var imagemId = elemento.Descendants().Attributes().FirstOrDefault(a => a.Name == R + "embed" || a.Name == R + "id")?.Value;
                if (imagemId is null) return "";
                if (parte.GetPartById(imagemId) is not ImagePart imagem || imagem.ContentType is not ("image/png" or "image/jpeg")) return "";
                using var origem = imagem.GetStream(); using var buffer = new MemoryStream(); origem.CopyTo(buffer);
                var extent = elemento.Descendants().FirstOrDefault(e => e.Name.LocalName == "extent");
                var largura = double.TryParse(extent?.Attribute("cx")?.Value, out var cx) ? Math.Min(cx / 9525, 1200) : 0;
                return $"<img alt=\"\" src=\"data:{imagem.ContentType};base64,{Convert.ToBase64String(buffer.ToArray())}\"{(largura > 0 ? $" style=\"width:{N(largura)}px;max-width:100%\"" : "")} />";
            }
            var filhos = string.Concat(elemento.Elements().Select(Render));
            if (nome == "p")
            {
                var pr = elemento.Element(W + "pPr"); var id = A(pr?.Element(W + "pStyle"), "val");
                var props = new List<XElement>(); if (estilos?.Element(W + "docDefaults")?.Element(W + "pPrDefault")?.Element(W + "pPr") is { } padrao) props.Add(padrao);
                props.AddRange(Herdados(id, "pPr")); if (pr is not null) props.Add(pr);
                var lista = pr?.Element(W + "numPr") is null ? "" : "• ";
                return $"<p style=\"{H(Estilo(props))}\">{lista}{(filhos.Length == 0 ? "<br>" : filhos)}</p>";
            }
            if (nome == "r")
            {
                var props = new List<XElement>(); if (estilos?.Element(W + "docDefaults")?.Element(W + "rPrDefault")?.Element(W + "rPr") is { } padrao) props.Add(padrao);
                var pId = A(elemento.Ancestors(W + "p").FirstOrDefault()?.Element(W + "pPr")?.Element(W + "pStyle"), "val");
                props.AddRange(Herdados(pId, "rPr")); var pr = elemento.Element(W + "rPr"); props.AddRange(Herdados(A(pr?.Element(W + "rStyle"), "val"), "rPr")); if (pr is not null) props.Add(pr);
                return $"<span style=\"{H(Estilo(props))}\">{filhos}</span>";
            }
            if (nome == "tbl") return $"<table style=\"border-collapse:collapse;width:100%\"><tbody>{filhos}</tbody></table>";
            if (nome == "tr") return $"<tr>{filhos}</tr>";
            if (nome == "tc")
            {
                var span = int.TryParse(A(elemento.Element(W + "tcPr")?.Element(W + "gridSpan"), "val"), out var n) && n is > 1 and <= 20 ? $" colspan=\"{n}\"" : "";
                return $"<td{span} style=\"border:1px solid #c6ccd5;padding:6px;vertical-align:top\">{filhos}</td>";
            }
            return filhos;
        }
        return Render(raiz);
    }

    public DocumentoModeloDTO Preencher(DocumentoModeloDTO modelo, IReadOnlyDictionary<string, string> valores)
        => new(PreencherHtml(modelo.Html, valores), PreencherHtml(modelo.Cabecalho, valores), PreencherHtml(modelo.Rodape, valores), modelo.Pagina);

    public bool UsaCampo(DocumentoModeloDTO modelo, string campo)
    {
        bool Contem(string html)
        {
            using var doc = new HtmlParser().ParseDocument(html);
            var texto = string.Concat(Textos(doc.Body!).Select(t => t.Data));
            return Token.Matches(texto).Any(match => match.Groups[1].Value == campo);
        }

        return Contem(modelo.Html) || Contem(modelo.Cabecalho) || Contem(modelo.Rodape);
    }

    public string TextoPreenchido(DocumentoModeloDTO? modelo, IReadOnlyDictionary<string, string> valores)
    {
        if (modelo is null) return "";
        using var html = new HtmlParser().ParseDocument(PreencherHtml(modelo.Html, valores));
        foreach (var br in html.QuerySelectorAll("br")) br.Replace(html.CreateTextNode("\n"));
        foreach (var bloco in html.QuerySelectorAll("p,li,h1,h2,h3")) bloco.AppendChild(html.CreateTextNode("\n"));
        return html.Body!.TextContent.TrimEnd();
    }
    private static string Hash(MainDocumentPart parte)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes(parte.Document!.OuterXml));
        hash.AppendData(Encoding.UTF8.GetBytes(parte.StyleDefinitionsPart?.Styles?.OuterXml ?? ""));
        foreach (var imagem in parte.ImageParts) { using var stream = imagem.GetStream(); hash.AppendData(SHA256.HashData(stream)); }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    private static string? LerHtmlEditor(MainDocumentPart parte)
    {
        foreach (var custom in parte.CustomXmlParts)
        {
            using var stream = custom.GetStream();
            using var reader = System.Xml.XmlReader.Create(stream, new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, MaxCharactersInDocument = 8 * 1024 * 1024 });
            var xml = XElement.Load(reader);
            // Alterações feitas no Word/desktop invalidam a cópia HTML, evitando exibir conteúdo antigo.
            if (xml.Name == Editor + "modelo" && xml.Attribute("hash")?.Value == Hash(parte)) return DocumentoDescricaoService.LimparHtml(xml.Value);
        }
        return null;
    }
    private static IEnumerable<IText> Textos(INode no)
        => no.ChildNodes.SelectMany(filho => filho is IText texto ? [texto] : Textos(filho));

    private static string PreencherHtml(string html, IReadOnlyDictionary<string, string>? valores)
    {
        using var doc = new HtmlParser().ParseDocument(html);
        var textos = Textos(doc.Body!).ToArray(); var original = string.Concat(textos.Select(t => t.Data));
        var nos = new List<(IText No, int Inicio, int Fim)>(); var pos = 0;
        foreach (var texto in textos) { nos.Add((texto, pos, pos + texto.Data.Length)); pos += texto.Data.Length; }
        foreach (Match match in Token.Matches(original).Cast<Match>().Reverse())
        {
            var campo = match.Groups[1].Value; ValidarCampo(campo);
            var valor = valores is null ? "{{" + campo + "}}" : valores.GetValueOrDefault(campo) ?? "";
            foreach (var (no, inicio, fim) in nos)
            {
                if (inicio <= match.Index && fim > match.Index) no.Data = no.Data[..(match.Index - inicio)] + valor + (fim >= match.Index + match.Length ? no.Data[(match.Index + match.Length - inicio)..] : "");
                else if (inicio > match.Index && inicio < match.Index + match.Length) no.Data = fim > match.Index + match.Length ? no.Data[(match.Index + match.Length - inicio)..] : "";
            }
        }
        return doc.Body!.InnerHtml;
    }
    private static PaginaModeloDTO Pagina(XElement? secao)
    {
        if (secao is null) return PaginaPadrao;
        double Medida(string tag, string attr, double padrao) => double.TryParse(A(secao.Element(W + tag), attr), out var v) && v is >= 0 and < 50000 ? Math.Round(v * 25.4 / 1440, 2) : padrao;
        var resultado = new PaginaModeloDTO(Medida("pgSz", "w", 210), Medida("pgSz", "h", 297), Medida("pgMar", "top", 20), Medida("pgMar", "right", 20), Medida("pgMar", "bottom", 20), Medida("pgMar", "left", 20));
        if (resultado.LarguraMm < 50 || resultado.AlturaMm < 50 || resultado.MargemEsquerdaMm + resultado.MargemDireitaMm >= resultado.LarguraMm || resultado.MargemSuperiorMm + resultado.MargemInferiorMm >= resultado.AlturaMm) throw Invalido("As dimensões da página do modelo são inválidas.");
        return resultado;
    }
    private static string A(XElement? elemento, string atributo) => elemento?.Attribute(W + atributo)?.Value ?? "";
    private static string H(string texto) => WebUtility.HtmlEncode(texto);
    private static string N(double valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);
    private static void ValidarCampo(string nome) { if (!CamposModelo.Permitido(nome)) throw Invalido($"O campo {nome[..Math.Min(nome.Length, 80)]} não está disponível. Use os campos de objeto oferecidos no editor."); }
    private static ExcecaoNegocio Invalido(string mensagem) => new(ErroNegocio.Validacao, mensagem);
}
