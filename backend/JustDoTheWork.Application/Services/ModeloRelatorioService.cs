using JustDoTheWork.Application.Abstractions.Documents;
using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Printing;
using JustDoTheWork.Application.Validation;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.Services;

public sealed class ModeloRelatorioService(IModeloRelatorioRepository repository, IDocumentoModeloService documentos)
{
    public Task<ResultadoPaginadoDTO<ModeloResumoDTO>> PesquisarAsync(FiltroModeloDTO filtro, CancellationToken ct = default)
    { ValidacaoDTO.Validar(filtro); return repository.PesquisarAsync(filtro, ct); }
    public Task<IReadOnlyList<TipoModeloDTO>> TiposAsync(CancellationToken ct = default) => repository.ObterTiposAsync(ct);
    public async Task<IReadOnlyList<CampoModeloDTO>> CamposAsync(CancellationToken ct = default)
    { await repository.ObterTiposAsync(ct); return CamposModelo.Todos; }
    public async Task<ModeloRelatorioDTO> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        ValidacaoDTO.ValidarId(id);
        var modelo = await repository.BuscarPorIdAsync(id, ct) ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Modelo de impressão não encontrado.");
        if (modelo.Texto is not { Length: > 0 }) return modelo with { DocumentoValido = true };
        try { return modelo with { Documento = documentos.Ler(modelo.Texto), DocumentoValido = true }; }
        catch (ExcecaoNegocio) { return modelo with { DocumentoValido = false }; } // preserva o arquivo original para baixar/substituir
    }
    public async Task<int> IncluirAsync(CriarModeloDTO dados, CancellationToken ct = default)
    { ValidacaoDTO.Validar(dados); await Preparar(dados, ct); return await repository.IncluirAsync(dados, ct); }
    public async Task EditarAsync(int id, EditarModeloDTO dados, CancellationToken ct = default)
    { ValidacaoDTO.ValidarId(id); ValidacaoDTO.Validar(dados); await Preparar(dados, ct); await repository.EditarAsync(id, dados, ct); }
    public Task ExcluirAsync(int id, RevisaoModeloDTO dados, CancellationToken ct = default)
    { ValidacaoDTO.ValidarId(id); ValidacaoDTO.Validar(dados); return repository.ExcluirAsync(id, dados.Revisao, ct); }
    private async Task Preparar(DadosModeloDTO dados, CancellationToken ct)
    {
        await repository.ObterTiposAsync(ct); // autoriza antes de interpretar um documento recebido
        if (dados.TextoHtml is not null) dados.Texto = await documentos.CriarAsync(dados.TextoHtml, ct);
        if (dados.Texto is { Length: > 0 }) _ = documentos.Ler(dados.Texto);
    }
}
