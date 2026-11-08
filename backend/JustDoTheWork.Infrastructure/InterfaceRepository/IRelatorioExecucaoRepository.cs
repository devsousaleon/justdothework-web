using JustDoTheWork.DTO;

namespace JustDoTheWork.Infrastructure.InterfaceRepository;

public interface IRelatorioExecucaoRepository
{
    Task<IReadOnlyList<ModeloResumoDTO>> ModelosDisponiveisAsync(CancellationToken ct = default);
    Task<DadosImpressaoDTO> BuscarDadosAsync(SolicitarImpressaoDTO dados, CancellationToken ct = default);
}
