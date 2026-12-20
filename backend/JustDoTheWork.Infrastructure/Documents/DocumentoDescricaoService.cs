using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Document = DocumentFormat.OpenXml.Wordprocessing.Document;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using HtmlToOpenXml;
using JustDoTheWork.Application.Abstractions.Documents;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Infrastructure.Documents;

public sealed class DocumentoDescricaoService : IDocumentoDescricaoService
{
    bool IDocumentoDescricaoService.TemConteudo(byte[]? bytes) => TemConteudo(bytes);
    bool IDocumentoDescricaoService.PodeAbrir(byte[]? bytes) => PodeAbrir(bytes);

    private const string NamespaceEditor = "urn:justdothework:web:descricao:1";
    private static readonly HashSet<string> Tags = new("p div span strong em b i u s strike h1 h2 h3 ul ol li blockquote br hr table thead tbody tr th td a img pre code sup sub".Split(' '));
    private static readonly HashSet<string> Remover = new("script style iframe object embed link meta base form input button svg math video audio source".Split(' '));
    private static readonly HashSet<string> Fontes = new(["Arial", "Calibri", "Segoe UI", "Times New Roman", "Georgia", "Courier New"], StringComparer.OrdinalIgnoreCase);
    private static readonly Regex Cor = new(@"^(#[0-9a-f]{3,8}|rgba?\([\d\s,.%]+\)|black|white|red|blue|green|yellow|transparent)$", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
    private static readonly Regex Medida = new(@"^\d{1,3}(\.\d{1,2})?(pt|px|%)$", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));

    public async Task<byte[]?> CriarAsync(string html, CancellationToken ct = default)
    {
        var seguro = LimparHtml(html);
        var texto = new HtmlParser().ParseDocument(seguro).Body!;
        if (!TextoVisivel(texto.TextContent) && texto.QuerySelector("img") is null) return null;
        await using var stream = new MemoryStream();
        using (var documento = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var principal = documento.AddMainDocumentPart();
            principal.Document = new Document(new Body());
            var conversor = new HtmlConverter(principal) { ImageProcessing = ImageProcessingMode.EmbedDataUriOnly };
            await conversor.ParseBody(seguro, ct);
            principal.Document.Body!.Append(new SectionProperties(new PageSize { Width = 11906, Height = 16838 },
                new PageMargin { Top = 1134, Bottom = 1134, Left = 1134, Right = 1134, Header = 720, Footer = 720, Gutter = 0 }));
            principal.Document.Save();
            // Mantém os estilos do editor Web entre leituras sem trocar o formato DOCX do desktop.
            var parte = principal.AddCustomXmlPart(CustomXmlPartType.CustomXml);
            var xml = new XElement(XName.Get("descricao", NamespaceEditor), seguro).ToString(SaveOptions.DisableFormatting);
            using var conteudo = new MemoryStream(Encoding.UTF8.GetBytes(xml));
            parte.FeedData(conteudo);
        }
        if (stream.Length > 10 * 1024 * 1024) throw Invalido("A descrição excede o limite de 10 MB.");
        return stream.ToArray();
    }

    public string? LerHtml(byte[]? bytes)
    {
        if (bytes is not { Length: > 0 }) return null;
        try
        {
            ValidarPacote(bytes);
            using var stream = new MemoryStream(bytes, writable: false);
            using var documento = WordprocessingDocument.Open(stream, false, new OpenSettings { MaxCharactersInPart = 8 * 1024 * 1024 });
            foreach (var parte in documento.MainDocumentPart?.CustomXmlParts ?? [])
            {
                using var origem = parte.GetStream();
                using var reader = XmlReader.Create(origem, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, MaxCharactersInDocument = 8 * 1024 * 1024 });
                var xml = XElement.Load(reader);
                if (xml.Name == XName.Get("descricao", NamespaceEditor)) return LimparHtml(xml.Value);
            }
        }
        catch (Exception erro) when (erro is InvalidDataException or OpenXmlPackageException or XmlException or IOException or ExcecaoNegocio) { }
        return null;
    }

    public static bool TemConteudo(byte[]? bytes)
    {
        if (bytes is not { Length: > 0 }) return false;
        try
        {
            ValidarPacote(bytes);
            using var stream = new MemoryStream(bytes, writable: false);
            using var documento = WordprocessingDocument.Open(stream, false, new OpenSettings { MaxCharactersInPart = 8 * 1024 * 1024 });
            var corpo = documento.MainDocumentPart?.Document?.Body;
            return corpo is not null && (corpo.Descendants<Text>().Any(texto => TextoVisivel(texto.Text)) || corpo.Descendants<Drawing>().Any() || corpo.Descendants<Picture>().Any());
        }
        catch (Exception erro) when (erro is InvalidDataException or OpenXmlPackageException or XmlException or IOException or ExcecaoNegocio) { return false; }
    }

    private static bool TextoVisivel(string texto) => texto.Any(letra => !char.IsWhiteSpace(letra) && letra is not ('\u200B' or '\uFEFF'));

    public static bool PodeAbrir(byte[]? bytes)
    {
        if (bytes is not { Length: > 0 }) return true;
        try
        {
            ValidarPacote(bytes);
            using var stream = new MemoryStream(bytes, writable: false);
            using var documento = WordprocessingDocument.Open(stream, false, new OpenSettings { MaxCharactersInPart = 8 * 1024 * 1024 });
            return documento.MainDocumentPart?.Document?.Body is not null;
        }
        catch (Exception erro) when (erro is InvalidDataException or OpenXmlPackageException or XmlException or IOException or ExcecaoNegocio) { return false; }
    }

    private static void ValidarPacote(byte[] bytes)
    {
        if (bytes.Length > 10 * 1024 * 1024) throw Invalido("A descrição excede o limite permitido.");
        using var stream = new MemoryStream(bytes, writable: false);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
        if (zip.Entries.Count > 1000 || zip.Entries.Sum(entrada => entrada.Length) > 40 * 1024 * 1024 ||
            zip.Entries.Any(entrada => entrada.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) && entrada.Length > 8 * 1024 * 1024))
            throw Invalido("O documento de descrição excede o limite permitido.");
    }

    public static string LimparHtml(string html)
    {
        if (html.Length > 4 * 1024 * 1024) throw Invalido("A descrição é muito grande.");
        using var documento = new HtmlParser().ParseDocument(html);
        var elementos = documento.QuerySelectorAll("*");
        if (elementos.Length > 20000) throw Invalido("A descrição possui elementos demais.");
        foreach (var elemento in elementos.Reverse())
        {
            var tag = elemento.LocalName;
            if (tag is "html" or "head" or "body") continue;
            if (Remover.Contains(tag)) { elemento.Remove(); continue; }
            if (!Tags.Contains(tag)) { elemento.Replace(elemento.ChildNodes.ToArray()); continue; }
            var estilo = elemento.GetAttribute("style");
            var href = elemento.GetAttribute("href");
            var src = elemento.GetAttribute("src");
            var colspan = elemento.GetAttribute("colspan");
            var rowspan = elemento.GetAttribute("rowspan");
            foreach (var atributo in elemento.Attributes.ToArray()) elemento.RemoveAttribute(atributo.Name);
            if (estilo is not null)
            {
                var regras = estilo.Split(';').Select(regra => regra.Split(':', 2)).Where(regra => regra.Length == 2)
                    .Select(regra => (Nome: regra[0].Trim().ToLowerInvariant(), Valor: regra[1].Trim().Trim('\'', '"')))
                    .Where(regra => EstiloPermitido(regra.Nome, regra.Valor)).Select(regra => $"{regra.Nome}:{regra.Valor}");
                elemento.SetAttribute("style", string.Join(';', regras));
            }
            if (tag == "a" && Uri.TryCreate(href, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto") elemento.SetAttribute("href", uri.AbsoluteUri);
            if (tag == "img")
            {
                if (!ImagemPermitida(src)) { elemento.Remove(); continue; }
                elemento.SetAttribute("src", src!);
            }
            if (tag is "th" or "td")
            {
                if (int.TryParse(colspan, out var colunas) && colunas is > 1 and <= 20) elemento.SetAttribute("colspan", colunas.ToString());
                if (int.TryParse(rowspan, out var linhas) && linhas is > 1 and <= 100) elemento.SetAttribute("rowspan", linhas.ToString());
            }
        }
        return documento.Body!.InnerHtml;
    }

    private static bool EstiloPermitido(string nome, string valor) => nome switch
    {
        "color" or "background-color" => Cor.IsMatch(valor),
        "font-family" => Fontes.Contains(valor),
        "font-size" => Medida.IsMatch(valor) && double.TryParse(valor[..^2], System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var tamanho) && tamanho is >= 8 and <= 96,
        "text-align" => valor is "left" or "center" or "right" or "justify",
        "font-weight" => valor is "bold" or "normal" or "700",
        "font-style" => valor is "italic" or "normal",
        "text-decoration" => valor is "underline" or "line-through" or "none",
        "width" => Medida.IsMatch(valor),
        _ => false,
    };

    private static bool ImagemPermitida(string? src)
    {
        if (src is null || src.Length > 3 * 1024 * 1024) return false;
        var png = src.StartsWith("data:image/png;base64,", StringComparison.OrdinalIgnoreCase);
        if (!png && !src.StartsWith("data:image/jpeg;base64,", StringComparison.OrdinalIgnoreCase)) return false;
        try
        {
            var bytes = Convert.FromBase64String(src[(src.IndexOf(',') + 1)..]);
            return png ? bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) : bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 });
        }
        catch (FormatException) { return false; }
    }
    private static ExcecaoNegocio Invalido(string mensagem) => new(ErroNegocio.Validacao, mensagem);
}
