namespace JustDoTheWork.Application.Abstractions.Documents;

public interface IDocumentoDescricaoService
{
    Task<byte[]?> CriarAsync(string html, CancellationToken ct = default);
    string? LerHtml(byte[]? bytes);
    bool TemConteudo(byte[]? bytes);
    bool PodeAbrir(byte[]? bytes);
}
