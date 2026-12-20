using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Security;
using JustDoTheWork.Application.Validation;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Application.Services;

public sealed class UsuarioService(IUsuarioRepository repository, ISenhaService senhas, IUsuarioAtual usuarioAtual)
{
    public Task<ResultadoPaginadoDTO<UsuarioDTO>> PesquisarAsync(FiltroPesquisaUsuarioDTO filtro, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(filtro);
        return repository.PesquisarAsync(filtro, ct);
    }
    public async Task<UsuarioDTO> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        ValidacaoDTO.ValidarId(id);
        return await repository.BuscarPorIdAsync(id, ct) ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Usuário não encontrado.");
    }
    public Task<IReadOnlyList<TipoUsuarioDTO>> ObterTiposUsuarioAsync(CancellationToken ct = default) => repository.ObterTiposUsuarioAsync(ct);
    public Task<IReadOnlyList<UsuarioSelecaoDTO>> PesquisarPorTipoAsync(string tipo, CancellationToken ct = default) => repository.PesquisarPorTipoAsync(tipo, ct);
    public async Task<int> InclusaoAsync(CriarUsuarioDTO dados, CancellationToken ct = default)
    {
        await ExigirTechLeadAsync(ct);
        ValidacaoDTO.Validar(dados);
        return await repository.InclusaoAsync(new Usuario { Nome = dados.Nome.Trim(), Logon = dados.Logon.Trim(), TipoUsuarioId = dados.TipoUsuarioId, Senha = senhas.GerarHash(dados.Senha) }, ct);
    }
    public async Task EdicaoAsync(int id, EditarUsuarioDTO dados, CancellationToken ct = default)
    {
        await ExigirTechLeadAsync(ct);
        ValidacaoDTO.ValidarId(id);
        ValidacaoDTO.Validar(dados);
        await repository.EdicaoAsync(id, dados, string.IsNullOrWhiteSpace(dados.Senha) ? null : senhas.GerarHash(dados.Senha), ct);
    }
    public Task ExclusaoAsync(int id, CancellationToken ct = default)
    {
        ValidacaoDTO.ValidarId(id);
        return repository.ExclusaoAsync(id, ct);
    }
    private async Task ExigirTechLeadAsync(CancellationToken ct)
    {
        AutorizacaoUsuario.ExigirTechLead(await usuarioAtual.ObterAsync(ct));
    }
}
