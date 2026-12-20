using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Abstractions.Persistence;

public interface IProjetoRepository
{
    Task<ResultadoPaginadoDTO<ProjetoDTO>> PesquisarAsync(FiltroPesquisaProjetoDTO filtro, CancellationToken ct = default);
    Task<ProjetoDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task<int> InclusaoAsync(SalvarProjetoDTO dados, CancellationToken ct = default);
    Task EdicaoAsync(int id, SalvarProjetoDTO dados, CancellationToken ct = default);
    Task ExclusaoAsync(int id, CancellationToken ct = default);
}
