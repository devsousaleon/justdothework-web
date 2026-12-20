using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Validation;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.Services;

public sealed class ProjetoService(IProjetoRepository repository)
{
    public Task<ResultadoPaginadoDTO<ProjetoDTO>> PesquisarAsync(FiltroPesquisaProjetoDTO filtro, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(filtro);
        return repository.PesquisarAsync(filtro, ct);
    }
    public async Task<ProjetoDTO> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        ValidacaoDTO.ValidarId(id);
        return await repository.BuscarPorIdAsync(id, ct) ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Projeto não encontrado.");
    }
    public Task<int> InclusaoAsync(SalvarProjetoDTO dados, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(dados);
        return repository.InclusaoAsync(dados, ct);
    }
    public Task EdicaoAsync(int id, SalvarProjetoDTO dados, CancellationToken ct = default)
    {
        ValidacaoDTO.ValidarId(id);
        ValidacaoDTO.Validar(dados);
        return repository.EdicaoAsync(id, dados, ct);
    }
    public Task ExclusaoAsync(int id, CancellationToken ct = default)
    {
        ValidacaoDTO.ValidarId(id);
        return repository.ExclusaoAsync(id, ct);
    }
}
