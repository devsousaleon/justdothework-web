using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Abstractions.Persistence;

public interface IModeloRelatorioRepository
{
    Task<ResultadoPaginadoDTO<ModeloResumoDTO>> PesquisarAsync(FiltroModeloDTO filtro, CancellationToken ct = default);
    Task<ModeloRelatorioDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<TipoModeloDTO>> ObterTiposAsync(CancellationToken ct = default);
    Task<int> IncluirAsync(DadosModeloDTO dados, CancellationToken ct = default);
    Task EditarAsync(int id, EditarModeloDTO dados, CancellationToken ct = default);
    Task ExcluirAsync(int id, string revisao, CancellationToken ct = default);
}
