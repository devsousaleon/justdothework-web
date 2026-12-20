using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Validation;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.Services;

public sealed class ExecucaoService(IExecucaoRepository repository, AtividadeService atividades)
{
    public Task<ResultadoPaginadoDTO<ExecucaoDTO>> PesquisarAsync(FiltroPesquisaExecucaoDTO filtro, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(filtro);
        return repository.PesquisarAsync(filtro, ct);
    }
    public async Task<ExecucaoDTO> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        ValidacaoDTO.ValidarId(id);
        return await repository.BuscarPorIdAsync(id, ct) ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Execução não encontrada ou sem permissão de acesso.");
    }
    public Task<IReadOnlyList<UsuarioSelecaoDTO>> UsuariosParaFiltroAsync(CancellationToken ct = default)
        => repository.UsuariosParaFiltroAsync(ct);
    public Task IniciarAsync(int atividadeId, VersaoAtividadeDTO versao, CancellationToken ct = default)
        => AlterarAsync(atividadeId, versao, StatusAtividade.Executando, ct);
    public Task PausarAsync(int atividadeId, VersaoAtividadeDTO versao, CancellationToken ct = default)
        => AlterarAsync(atividadeId, versao, StatusAtividade.Pausado, ct);
    public Task EncerrarAsync(int atividadeId, VersaoAtividadeDTO versao, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(versao);
        if (versao.StatusAtual != StatusAtividade.Executando)
            throw new ExcecaoNegocio(ErroNegocio.Validacao, "Somente uma atividade em execução pode ter o período encerrado.");
        return AlterarAsync(atividadeId, versao, StatusAtividade.Pendente, ct);
    }
    private Task AlterarAsync(int id, VersaoAtividadeDTO versao, StatusAtividade destino, CancellationToken ct)
    {
        ValidacaoDTO.Validar(versao);
        return atividades.AlterarStatusAsync(id, new AlterarStatusAtividadeDTO
        {
            StatusAtual = versao.StatusAtual, EtapaAtual = versao.EtapaAtual,
            UsuarioResponsavelAtualId = versao.UsuarioResponsavelAtualId, Revisao = versao.Revisao, NovoStatus = destino,
        }, ct);
    }
}
