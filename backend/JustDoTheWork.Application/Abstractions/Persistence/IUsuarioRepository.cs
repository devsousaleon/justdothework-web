using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Application.Abstractions.Persistence;

public interface IUsuarioRepository
{
    Task<ResultadoPaginadoDTO<UsuarioDTO>> PesquisarAsync(FiltroPesquisaUsuarioDTO filtro, CancellationToken ct = default);
    Task<UsuarioDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<TipoUsuarioDTO>> ObterTiposUsuarioAsync(CancellationToken ct = default);
    Task<IReadOnlyList<UsuarioSelecaoDTO>> PesquisarPorTipoAsync(string tipo, CancellationToken ct = default);
    Task<int> InclusaoAsync(Usuario usuario, CancellationToken ct = default);
    Task EdicaoAsync(int id, DadosUsuarioDTO dados, string? senhaHash, CancellationToken ct = default);
    Task ExclusaoAsync(int id, CancellationToken ct = default);
}
