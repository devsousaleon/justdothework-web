using JustDoTheWork.DTO;
using JustDoTheWork.Entity;

namespace JustDoTheWork.Infrastructure.InterfaceRepository;

public interface IExecucaoRepository
{
    Task<ResultadoPaginadoDTO<ExecucaoDTO>> PesquisarAsync(FiltroPesquisaExecucaoDTO filtro, CancellationToken ct = default);
    Task<ExecucaoDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<UsuarioSelecaoDTO>> UsuariosParaFiltroAsync(CancellationToken ct = default);
    Task IniciarNoContextoAsync(JustDoTheWorkDbContext context, int atividadeId, int usuarioId, EtapaAtividade etapa, DateTime agora, CancellationToken ct);
    Task EncerrarNoContextoAsync(JustDoTheWorkDbContext context, int atividadeId, DateTime agora, CancellationToken ct);
}
