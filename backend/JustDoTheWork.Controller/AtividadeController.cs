using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Infrastructure.InterfaceRepository;

namespace JustDoTheWork.Controller;

public sealed class AtividadeController(IAtividadeRepository repository, DocumentoDescricaoService documentos)
{
    public Task<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>> PesquisarAsync(FiltroPesquisaAtividadeDTO filtro, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(filtro);
        return repository.PesquisarAsync(filtro, ct);
    }
    public async Task<AtividadeDTO> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        ValidacaoDTO.ValidarId(id);
        var atividade = await repository.BuscarPorIdAsync(id, ct) ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Atividade não encontrada ou sem permissão de acesso.");
        return atividade with { DescricaoHtml = documentos.LerHtml(atividade.Descricao), DescricaoValida = DocumentoDescricaoService.PodeAbrir(atividade.Descricao) };
    }
    public async Task<int> InclusaoAsync(CriarAtividadeDTO dados, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(dados);
        await PrepararDescricao(dados, ct);
        return await repository.InclusaoAsync(dados, ct);
    }
    public async Task EdicaoAsync(int id, EditarAtividadeDTO dados, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(dados);
        ValidarAlteracao(id, dados.Versao);
        await PrepararDescricao(dados, ct);
        await repository.EdicaoAsync(id, dados, ct);
    }
    public Task AlterarStatusAsync(int id, AlterarStatusAtividadeDTO dados, CancellationToken ct = default)
    {
        ValidarAlteracao(id, dados);
        if (!FluxoAtividade.TransicaoPermitida(dados.StatusAtual, dados.NovoStatus))
            throw new ExcecaoNegocio(ErroNegocio.Validacao, "Essa transição não é permitida. Use Avançar etapa para encaminhar ou finalizar.");
        return repository.AlterarStatusAsync(id, dados, ct);
    }
    public async Task AvancarAtividadeAsync(int id, AvancarAtividadeDTO dados, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(dados);
        ValidarAlteracao(id, dados.Versao);
        await PrepararDescricao(dados, ct);
        if (!DocumentoDescricaoService.TemConteudo(dados.Descricao)) throw new ExcecaoNegocio(ErroNegocio.Validacao, "É necessário informar a descrição da atividade antes de avançar.");
        await repository.AvancarAtividadeAsync(id, dados, ct);
    }
    public Task CancelarAtividadeAsync(int id, VersaoAtividadeDTO versao, CancellationToken ct = default)
    {
        ValidarAlteracao(id, versao);
        return repository.CancelarAtividadeAsync(id, versao, ct);
    }
    public async Task DevolverDesenvolvedorAsync(int id, DevolverDesenvolvedorDTO dados, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(dados);
        ValidarAlteracao(id, dados.Versao);
        await PrepararDescricao(dados, ct);
        await repository.DevolverDesenvolvedorAsync(id, dados, ct);
    }
    public Task VincularResponsavelAsync(int id, VincularResponsavelDTO dados, CancellationToken ct = default)
    {
        ValidarAlteracao(id, dados);
        return repository.VincularResponsavelAsync(id, dados, ct);
    }
    public Task ExclusaoAsync(int id, VersaoAtividadeDTO versao, CancellationToken ct = default)
    {
        ValidarAlteracao(id, versao);
        return repository.ExclusaoAsync(id, versao, ct);
    }
    private static void ValidarAlteracao(int id, VersaoAtividadeDTO versao)
    {
        ValidacaoDTO.ValidarId(id);
        ValidacaoDTO.Validar(versao);
    }

    private async Task PrepararDescricao(DadosAtividadeDTO dados, CancellationToken ct)
    {
        if (dados.DescricaoHtml is not null) dados.Descricao = await documentos.CriarAsync(dados.DescricaoHtml, ct);
    }
}
