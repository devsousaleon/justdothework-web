using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Abstractions.Persistence;

public interface IRelatorioExecucaoRepository
{
    Task<IReadOnlyList<ModeloResumoDTO>> ModelosDisponiveisAsync(CancellationToken ct = default);
    Task<DadosImpressaoDTO> BuscarDadosAsync(SolicitarImpressaoDTO dados,
        Func<byte[]?, (DocumentoModeloDTO Documento, bool IncluirDescricao)> prepararModelo, CancellationToken ct = default);
}
