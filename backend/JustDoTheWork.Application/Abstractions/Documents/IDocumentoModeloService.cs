using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Abstractions.Documents;

public interface IDocumentoModeloService
{
    Task<byte[]?> CriarAsync(string html, CancellationToken ct = default);
    DocumentoModeloDTO Ler(byte[] bytes, IReadOnlyDictionary<string, string>? valores = null);
    bool UsaCampo(DocumentoModeloDTO modelo, string campo);
    DocumentoModeloDTO Preencher(DocumentoModeloDTO modelo, IReadOnlyDictionary<string, string> valores);
    string TextoPreenchido(DocumentoModeloDTO? modelo, IReadOnlyDictionary<string, string> valores);
    bool TemConteudo(byte[]? bytes);
}
