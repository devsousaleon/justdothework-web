using JustDoTheWork.DTO;

namespace JustDoTheWork.Infrastructure.InterfaceRepository;

public interface IProjetoRepository
{
    Task<ResultadoPaginadoDTO<ProjetoDTO>> PesquisarAsync(FiltroPesquisaProjetoDTO filtro, CancellationToken ct = default);
    Task<ProjetoDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task<int> InclusaoAsync(SalvarProjetoDTO dados, CancellationToken ct = default);
    Task EdicaoAsync(int id, SalvarProjetoDTO dados, CancellationToken ct = default);
    Task ExclusaoAsync(int id, CancellationToken ct = default);
}
