using JustDoTheWork.Application.Abstractions.Documents;
using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.Abstractions.Time;
using JustDoTheWork.Application.Concurrency;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Application.Services;

public sealed class MovimentacaoAtividadeService(IAtividadeRepository repository, IUsuarioAtual usuarioAtual, IRelogioAplicacao relogio,
    IDocumentoDescricaoService documentos)
{
    public async Task<int> InclusaoAsync(CriarAtividadeDTO dados, CancellationToken ct = default)
    {
        var usuario = await usuarioAtual.ObterAsync(ct);
        if (!usuario.EhTechLead && !string.Equals(usuario.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase))
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o Historiador ou o Tech Lead pode cadastrar atividades.");
        var responsavelId = usuario.EhTechLead ? dados.UsuarioResponsavelId : usuario.Id;
        var atividade = new Atividade
        {
            Nome = dados.Nome.Trim(), Descricao = dados.Descricao, ProjetoId = dados.ProjetoId,
            Status = StatusAtividade.Pendente, Etapa = EtapaAtividade.Historiador,
            UsuarioResponsavelId = responsavelId, DataCriacao = relogio.Agora, DataFinalizacao = null,
        };
        await repository.EmTransacaoAsync(async context =>
        {
            await ValidarProjetoAsync(context, dados.ProjetoId, ct);
            // O cadastro Web exige somente nome e projeto. O Tech Lead pode vincular o Historiador depois.
            if (responsavelId.HasValue || !usuario.EhTechLead)
                await ValidarResponsavelAsync(context, responsavelId, EtapaAtividade.Historiador, ct);
            context.AdicionarAtividade(atividade);
            return true;
        }, ct);
        return atividade.Id;
    }

    public Task EdicaoAsync(int id, EditarAtividadeDTO dados, CancellationToken ct = default)
        => AlterarAsync(id, dados.Versao, async (context, atividade, _) =>
        {
            if (!PoliticaAtividade.PodeEditar(atividade))
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "Atividades finalizadas ou canceladas não podem ser editadas.");
            await ValidarProjetoAsync(context, dados.ProjetoId, ct);
            AtualizarDados(atividade, dados);
        }, ct);

    public Task AlterarStatusAsync(int id, AlterarStatusAtividadeDTO dados, CancellationToken ct = default)
        => AlterarAsync(id, dados, async (context, atividade, usuario) =>
        {
            if (dados.NovoStatus == StatusAtividade.Executando && PoliticaAtividade.PodeAssumir(atividade, usuario.Id, usuario.TipoUsuario))
                atividade.UsuarioResponsavelId = usuario.Id;
            else ExigirResponsavel(atividade, usuario);
            if (!FluxoAtividade.TransicaoPermitida(atividade.Status, dados.NovoStatus))
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "Transição não permitida. Use Avançar etapa para encaminhar ou finalizar a atividade.");
            var agora = relogio.Agora;
            if (dados.NovoStatus == StatusAtividade.Executando)
                await IniciarExecucaoAsync(context, id, usuario.Id, atividade.Etapa, agora, ct);
            else if (atividade.Status == StatusAtividade.Executando)
                await EncerrarExecucoesAsync(context, id, agora, ct);
            atividade.Status = dados.NovoStatus;
        }, ct);

    public Task AvancarAtividadeAsync(int id, AvancarAtividadeDTO dados, CancellationToken ct = default)
        => AlterarAsync(id, dados.Versao, async (context, atividade, usuario) =>
        {
            ExigirResponsavel(atividade, usuario);
            var descricao = dados.PreservarDescricao ? atividade.Descricao : dados.Descricao;
            if (!documentos.TemConteudo(descricao))
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "É necessário informar a descrição da atividade antes de avançar.");
            await ValidarProjetoAsync(context, dados.ProjetoId, ct);
            var proxima = FluxoAtividade.ProximaEtapa(atividade.Etapa);
            if (proxima != EtapaAtividade.Finalizada)
                await ValidarResponsavelAsync(context, dados.UsuarioDestinoId, proxima, ct);
            else if (dados.UsuarioDestinoId.HasValue)
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "A conclusão pelo QA Tester não possui próximo responsável.");
            AtualizarDados(atividade, dados);
            var agora = relogio.Agora;
            await EncerrarExecucoesAsync(context, id, agora, ct);
            if (atividade.Etapa == EtapaAtividade.Desenvolvedor) atividade.UltimoDesenvolvedorId = atividade.UsuarioResponsavelId;
            atividade.Etapa = proxima;
            atividade.RetornoExclusivo = false;
            atividade.Status = proxima == EtapaAtividade.Finalizada ? StatusAtividade.Finalizado : StatusAtividade.Pendente;
            atividade.DataFinalizacao = proxima == EtapaAtividade.Finalizada ? agora : null;
            if (proxima != EtapaAtividade.Finalizada) atividade.UsuarioResponsavelId = dados.UsuarioDestinoId;
        }, ct);

    public Task DevolverDesenvolvedorAsync(int id, DevolverDesenvolvedorDTO dados, CancellationToken ct = default)
        => AlterarAsync(id, dados.Versao, async (context, atividade, usuario) =>
        {
            ExigirResponsavel(atividade, usuario);
            if (atividade.Etapa != EtapaAtividade.QATester)
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "Somente a etapa de testes pode devolver a atividade ao desenvolvedor.");
            var ultimaExecucao = await context.UltimoDesenvolvedorAsync(id, ct);
            var desenvolvedorId = ultimaExecucao ?? atividade.UltimoDesenvolvedorId;
            if (!desenvolvedorId.HasValue)
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "Esta atividade antiga não registra o desenvolvedor anterior. O Tech Lead precisa regularizar o histórico antes da devolução.");
            await ValidarProjetoAsync(context, dados.ProjetoId, ct);
            await ValidarResponsavelAsync(context, desenvolvedorId, EtapaAtividade.Desenvolvedor, ct);
            AtualizarDados(atividade, dados);
            await EncerrarExecucoesAsync(context, id, relogio.Agora, ct);
            atividade.Etapa = EtapaAtividade.Desenvolvedor;
            atividade.Status = StatusAtividade.Pendente;
            atividade.DataFinalizacao = null;
            atividade.UsuarioResponsavelId = desenvolvedorId;
            atividade.UltimoDesenvolvedorId = desenvolvedorId;
            atividade.RetornoExclusivo = true;
        }, ct);

    public Task CancelarAtividadeAsync(int id, VersaoAtividadeDTO versao, CancellationToken ct = default)
        => AlterarAsync(id, versao, async (context, atividade, usuario) =>
        {
            ExigirCancelamento(atividade, usuario);
            var agora = relogio.Agora;
            await EncerrarExecucoesAsync(context, id, agora, ct);
            atividade.Status = StatusAtividade.Cancelado;
            atividade.DataFinalizacao = agora;
        }, ct);

    public Task VincularResponsavelAsync(int id, VincularResponsavelDTO dados, CancellationToken ct = default)
        => AlterarAsync(id, dados, async (context, atividade, usuario) =>
        {
            if (!usuario.EhTechLead) throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o Tech Lead pode vincular responsáveis às atividades antigas.");
            if (atividade.UsuarioResponsavelId.HasValue || !FluxoAtividade.EstaAberta(atividade.Status))
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "Esta operação é exclusiva para atividades abertas sem responsável.");
            await ValidarResponsavelAsync(context, dados.UsuarioResponsavelId, atividade.Etapa, ct);
            await EncerrarExecucoesAsync(context, id, relogio.Agora, ct);
            atividade.UsuarioResponsavelId = dados.UsuarioResponsavelId;
            atividade.Status = StatusAtividade.Pendente;
        }, ct);

    public Task ExclusaoAsync(int id, VersaoAtividadeDTO versao, CancellationToken ct = default)
        => AlterarAsync(id, versao, async (context, atividade, usuario) =>
        {
            if (!usuario.EhTechLead && (atividade.UsuarioResponsavelId != usuario.Id || !string.Equals(usuario.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase)))
                throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o Historiador responsável ou o Tech Lead pode excluir esta atividade.");
            if (atividade.Etapa != EtapaAtividade.Historiador || atividade.Status is not (StatusAtividade.Pendente or StatusAtividade.Analise))
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "Somente atividades pendentes ou em análise na primeira etapa podem ser excluídas.");
            if (await context.TemExecucoesAsync(id, ct))
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "Uma atividade com execuções deve ser cancelada em vez de excluída.");
            context.RemoverAtividade(atividade);
        }, ct);

    private async Task AlterarAsync(int id, VersaoAtividadeDTO versao,
        Func<ITransacaoAtividade, Atividade, UsuarioSessaoDTO, Task> alteracao, CancellationToken ct)
    {
        var usuario = await usuarioAtual.ObterAsync(ct);
        await repository.EmTransacaoAsync(async context =>
        {
            var atividade = await context.BuscarParaAlterarAsync(id, usuario, ct)
                ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Atividade não encontrada ou sem permissão de acesso.");
            if (atividade.Status != versao.StatusAtual || atividade.Etapa != versao.EtapaAtual || atividade.UsuarioResponsavelId != versao.UsuarioResponsavelAtualId)
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "A atividade mudou de status, etapa ou responsável. Atualize a consulta.");
            if (versao.Revisao is not null && !string.Equals(versao.Revisao, RevisaoAtividade.Calcular(atividade), StringComparison.Ordinal))
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "Os dados ou a descrição foram alterados por outro usuário. Recarregue a atividade antes de gravar.");
            await alteracao(context, atividade, usuario);
            return true;
        }, ct);
    }

    private static void ExigirResponsavel(Atividade atividade, UsuarioSessaoDTO usuario)
    {
        if (!PoliticaAtividade.PodeMovimentar(atividade, usuario.Id, usuario.TipoUsuario))
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o responsável pela etapa atual pode alterar esta atividade.");
    }

    private static void ExigirCancelamento(Atividade atividade, UsuarioSessaoDTO usuario)
    {
        if (!PoliticaAtividade.PodeCancelar(atividade, usuario.Id, usuario.TipoUsuario))
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o responsável pela etapa ou o Tech Lead pode cancelar esta atividade.");
    }

    private static async Task ValidarProjetoAsync(ITransacaoAtividade context, int id, CancellationToken ct)
    {
        if (!await context.ProjetoExisteAsync(id, ct))
            throw new ExcecaoNegocio(ErroNegocio.Validacao, "Selecione um projeto existente.");
    }

    private static async Task ValidarResponsavelAsync(ITransacaoAtividade context, int? id, EtapaAtividade etapa, CancellationToken ct)
    {
        var tipoEsperado = FluxoAtividade.TipoUsuarioPorEtapa(etapa).ToUpperInvariant();
        var valido = id is > 0 && await context.ResponsavelValidoAsync(id.Value, tipoEsperado, ct);
        if (!valido) throw new ExcecaoNegocio(ErroNegocio.Validacao, $"Selecione um responsável do tipo {FluxoAtividade.TipoUsuarioPorEtapa(etapa)}.");
    }

    private static void AtualizarDados(Atividade atividade, AlterarDadosAtividadeDTO dados)
    {
        atividade.Nome = dados.Nome.Trim();
        if (!dados.PreservarDescricao) atividade.Descricao = dados.Descricao;
        atividade.ProjetoId = dados.ProjetoId;
    }

    private static async Task IniciarExecucaoAsync(ITransacaoAtividade context, int atividadeId, int usuarioId, EtapaAtividade etapa, DateTime agora, CancellationToken ct)
    {
        if (await context.TemExecucaoAbertaAsync(atividadeId, ct))
            throw new ExcecaoNegocio(ErroNegocio.Conflito, "A atividade já possui uma execução em andamento.");
        context.AdicionarExecucao(new Execucao { AtividadeId = atividadeId, UsuarioId = usuarioId, Etapa = etapa, DataInicio = agora });
    }

    private static async Task EncerrarExecucoesAsync(ITransacaoAtividade context, int atividadeId, DateTime agora, CancellationToken ct)
    {
        foreach (var execucao in await context.ExecucoesAbertasAsync(atividadeId, ct)) execucao.DataFim = agora;
    }
}
