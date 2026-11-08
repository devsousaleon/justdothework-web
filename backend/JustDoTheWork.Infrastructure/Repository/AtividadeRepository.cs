using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using JustDoTheWork.Infrastructure.InterfaceRepository;
using JustDoTheWork.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Repository;

public sealed class AtividadeRepository(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual,
    IExecucaoRepository execucoes, RelogioAplicacao relogio) : RepositoryBase(factory, usuarioAtual), IAtividadeRepository
{
    public async Task<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>> PesquisarAsync(FiltroPesquisaAtividadeDTO filtro, CancellationToken ct = default)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var consulta = ConsultaAtividade.Filtrar(context.Atividades.AsNoTracking(), usuario);
        if (!string.IsNullOrWhiteSpace(filtro.Nome)) consulta = consulta.Where(atividade => atividade.Nome.Contains(filtro.Nome.Trim()));
        if (filtro.Status.HasValue) consulta = consulta.Where(atividade => atividade.Status == filtro.Status);
        if (filtro.ProjetoId.HasValue) consulta = consulta.Where(atividade => atividade.ProjetoId == filtro.ProjetoId);
        if (filtro.DataInicioCriacao.HasValue)
        {
            var inicio = filtro.DataInicioCriacao.Value.ToDateTime(TimeOnly.MinValue);
            if (inicio >= System.Data.SqlTypes.SqlDateTime.MinValue.Value) consulta = consulta.Where(atividade => atividade.DataCriacao >= inicio);
        }
        if (filtro.DataFimCriacao.HasValue && filtro.DataFimCriacao.Value < DateOnly.MaxValue)
        {
            var fim = filtro.DataFimCriacao.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = fim < System.Data.SqlTypes.SqlDateTime.MinValue.Value
                ? consulta.Where(atividade => false) : consulta.Where(atividade => atividade.DataCriacao < fim);
        }
        var resultado = from atividade in consulta
                        join projeto in context.Projetos.AsNoTracking() on atividade.ProjetoId equals projeto.Id into projetos
                        from projeto in projetos.DefaultIfEmpty()
                        join responsavel in context.Usuarios.AsNoTracking() on atividade.UsuarioResponsavelId equals responsavel.Id into responsaveis
                        from responsavel in responsaveis.DefaultIfEmpty()
                        orderby atividade.DataCriacao descending, atividade.Id descending
                        select new ResultadoPesquisaAtividadeDTO(atividade.Id, atividade.Nome, atividade.Status,
                            atividade.ProjetoId, projeto == null ? "Sem projeto" : projeto.Nome, atividade.DataCriacao,
                            atividade.Etapa, atividade.UsuarioResponsavelId, responsavel == null ? "Sem responsável" : responsavel.Nome)
                        { RetornoExclusivo = atividade.RetornoExclusivo };
        return await PaginarAsync(resultado, filtro, ct);
    }

    public async Task<AtividadeDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var resultado = await (from atividade in ConsultaAtividade.Filtrar(context.Atividades.AsNoTracking(), usuario)
                      join projeto in context.Projetos.AsNoTracking() on atividade.ProjetoId equals projeto.Id into projetos
                      from projeto in projetos.DefaultIfEmpty()
                      join responsavel in context.Usuarios.AsNoTracking() on atividade.UsuarioResponsavelId equals responsavel.Id into responsaveis
                      from responsavel in responsaveis.DefaultIfEmpty()
                      where atividade.Id == id
                      select new AtividadeDTO(atividade.Id, atividade.Nome, atividade.Descricao, atividade.Status,
                          atividade.DataCriacao, atividade.DataFinalizacao, atividade.ProjetoId, projeto == null ? "Sem projeto" : projeto.Nome,
                          atividade.Etapa, atividade.UsuarioResponsavelId, responsavel == null ? "Sem responsável" : responsavel.Nome)
                      { TemExecucoes = context.Execucoes.Any(execucao => execucao.AtividadeId == atividade.Id), UltimoDesenvolvedorId = atividade.UltimoDesenvolvedorId, RetornoExclusivo = atividade.RetornoExclusivo })
            .SingleOrDefaultAsync(ct);
        return resultado is null ? null : resultado with { Revisao = RevisaoAtividade.Calcular(resultado) };
    }

    public async Task<int> InclusaoAsync(CriarAtividadeDTO dados, CancellationToken ct = default)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        if (!usuario.EhTechLead && !string.Equals(usuario.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase))
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o Historiador ou o Tech Lead pode cadastrar atividades.");
        var responsavelId = usuario.EhTechLead ? dados.UsuarioResponsavelId : usuario.Id;
        var atividade = new Atividade
        {
            Nome = dados.Nome.Trim(), Descricao = dados.Descricao, ProjetoId = dados.ProjetoId,
            Status = StatusAtividade.Pendente, Etapa = EtapaAtividade.Historiador,
            UsuarioResponsavelId = responsavelId, DataCriacao = relogio.Agora, DataFinalizacao = null,
        };
        await EmTransacaoAsync(async context =>
        {
            await ValidarProjetoAsync(context, dados.ProjetoId, ct);
            // O cadastro Web exige somente nome e projeto. O Tech Lead pode vincular o Historiador depois.
            if (responsavelId.HasValue || !usuario.EhTechLead)
                await ValidarResponsavelAsync(context, responsavelId, EtapaAtividade.Historiador, ct);
            context.Atividades.Add(atividade);
            return true;
        }, ct);
        return atividade.Id;
    }

    public Task EdicaoAsync(int id, EditarAtividadeDTO dados, CancellationToken ct = default)
        => AlterarAsync(id, dados.Versao, async (context, atividade, _) =>
        {
            if (!ConsultaAtividade.PodeEditar(atividade))
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "Atividades finalizadas ou canceladas não podem ser editadas.");
            await ValidarProjetoAsync(context, dados.ProjetoId, ct);
            AtualizarDados(atividade, dados);
        }, ct);

    public Task AlterarStatusAsync(int id, AlterarStatusAtividadeDTO dados, CancellationToken ct = default)
        => AlterarAsync(id, dados, async (context, atividade, usuario) =>
        {
            if (dados.NovoStatus == StatusAtividade.Executando && ConsultaAtividade.PodeAssumir(atividade, usuario))
                atividade.UsuarioResponsavelId = usuario.Id;
            else ExigirResponsavel(atividade, usuario);
            if (!FluxoAtividade.TransicaoPermitida(atividade.Status, dados.NovoStatus))
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "Transição não permitida. Use Avançar etapa para encaminhar ou finalizar a atividade.");
            var agora = relogio.Agora;
            if (dados.NovoStatus == StatusAtividade.Executando)
                await execucoes.IniciarNoContextoAsync(context, id, usuario.Id, atividade.Etapa, agora, ct);
            else if (atividade.Status == StatusAtividade.Executando)
                await execucoes.EncerrarNoContextoAsync(context, id, agora, ct);
            atividade.Status = dados.NovoStatus;
        }, ct);

    public Task AvancarAtividadeAsync(int id, AvancarAtividadeDTO dados, CancellationToken ct = default)
        => AlterarAsync(id, dados.Versao, async (context, atividade, usuario) =>
        {
            ExigirResponsavel(atividade, usuario);
            if (dados.Descricao is not { Length: > 0 })
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "Informe os requisitos da atividade antes de avançar.");
            await ValidarProjetoAsync(context, dados.ProjetoId, ct);
            var proxima = FluxoAtividade.ProximaEtapa(atividade.Etapa);
            if (proxima != EtapaAtividade.Finalizada)
                await ValidarResponsavelAsync(context, dados.UsuarioDestinoId, proxima, ct);
            else if (dados.UsuarioDestinoId.HasValue)
                throw new ExcecaoNegocio(ErroNegocio.Validacao, "A conclusão pelo QA Tester não possui próximo responsável.");
            AtualizarDados(atividade, dados);
            var agora = relogio.Agora;
            await execucoes.EncerrarNoContextoAsync(context, id, agora, ct);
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
            var ultimaExecucao = await context.Execucoes.Where(execucao => execucao.AtividadeId == id && execucao.Etapa == EtapaAtividade.Desenvolvedor && execucao.UsuarioId != null && execucao.DataFim != null)
                .OrderByDescending(execucao => execucao.DataFim).ThenByDescending(execucao => execucao.Id)
                .Select(execucao => execucao.UsuarioId).FirstOrDefaultAsync(ct);
            var desenvolvedorId = ultimaExecucao ?? atividade.UltimoDesenvolvedorId;
            if (!desenvolvedorId.HasValue)
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "Esta atividade antiga não registra o desenvolvedor anterior. O Tech Lead precisa regularizar o histórico antes da devolução.");
            await ValidarProjetoAsync(context, dados.ProjetoId, ct);
            await ValidarResponsavelAsync(context, desenvolvedorId, EtapaAtividade.Desenvolvedor, ct);
            AtualizarDados(atividade, dados);
            await execucoes.EncerrarNoContextoAsync(context, id, relogio.Agora, ct);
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
            await execucoes.EncerrarNoContextoAsync(context, id, agora, ct);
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
            await execucoes.EncerrarNoContextoAsync(context, id, relogio.Agora, ct);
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
            if (await context.Execucoes.AnyAsync(execucao => execucao.AtividadeId == id, ct))
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "Uma atividade com execuções deve ser cancelada em vez de excluída.");
            context.Atividades.Remove(atividade);
        }, ct);

    private async Task AlterarAsync(int id, VersaoAtividadeDTO versao,
        Func<JustDoTheWorkDbContext, Atividade, UsuarioSessaoDTO, Task> alteracao, CancellationToken ct)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        await EmTransacaoAsync(async context =>
        {
            // O bloqueio de atualização serializa a disputa pela mesma tarefa no SQL Server.
            // A atribuição e o período são confirmados juntos, no SaveChanges da transação.
            var origem = context.Database.IsSqlServer()
                ? context.Atividades.FromSqlInterpolated($"SELECT * FROM dbo.Atividade WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}")
                : context.Atividades.AsQueryable();
            var atividade = await ConsultaAtividade.Filtrar(origem, usuario).SingleOrDefaultAsync(atividade => atividade.Id == id, ct)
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
        if (!ConsultaAtividade.PodeMovimentar(atividade, usuario))
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o responsável pela etapa atual pode alterar esta atividade.");
    }

    private static void ExigirCancelamento(Atividade atividade, UsuarioSessaoDTO usuario)
    {
        if (!ConsultaAtividade.PodeCancelar(atividade, usuario))
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o responsável pela etapa ou o Tech Lead pode cancelar esta atividade.");
    }

    private static async Task ValidarProjetoAsync(JustDoTheWorkDbContext context, int id, CancellationToken ct)
    {
        if (!await context.Projetos.AnyAsync(projeto => projeto.Id == id, ct))
            throw new ExcecaoNegocio(ErroNegocio.Validacao, "Selecione um projeto existente.");
    }

    private static async Task ValidarResponsavelAsync(JustDoTheWorkDbContext context, int? id, EtapaAtividade etapa, CancellationToken ct)
    {
        var tipoEsperado = FluxoAtividade.TipoUsuarioPorEtapa(etapa).ToUpperInvariant();
        var valido = id is > 0 && await (from usuario in context.Usuarios
                                        join tipo in context.TiposUsuario on usuario.TipoUsuarioId equals tipo.Id
                                        where usuario.Id == id && tipo.Tipo.ToUpper() == tipoEsperado
                                        select usuario.Id).AnyAsync(ct);
        if (!valido) throw new ExcecaoNegocio(ErroNegocio.Validacao, $"Selecione um responsável do tipo {FluxoAtividade.TipoUsuarioPorEtapa(etapa)}.");
    }

    private static void AtualizarDados(Atividade atividade, DadosAtividadeDTO dados)
    {
        atividade.Nome = dados.Nome.Trim();
        atividade.Descricao = dados.Descricao;
        atividade.ProjetoId = dados.ProjetoId;
    }
}
