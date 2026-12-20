using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.Abstractions.Persistence;

public interface IExecucaoRepository
{
    Task<ResultadoPaginadoDTO<ExecucaoDTO>> PesquisarAsync(FiltroPesquisaExecucaoDTO filtro, CancellationToken ct = default);
    Task<ExecucaoDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<UsuarioSelecaoDTO>> UsuariosParaFiltroAsync(CancellationToken ct = default);
}
