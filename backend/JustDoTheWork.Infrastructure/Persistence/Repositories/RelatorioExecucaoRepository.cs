using System.Globalization;
using System.Text;
using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence.Repositories;

public sealed class RelatorioExecucaoRepository(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual)
    : RepositoryBase(factory, usuarioAtual), IRelatorioExecucaoRepository
{
    public async Task<IReadOnlyList<ModeloResumoDTO>> ModelosDisponiveisAsync(CancellationToken ct = default)
    {
        await ExigirGestaoModelosAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var tipos = await TiposHistorico(context, ct);
        return await (from modelo in context.ModelosRelatorio.AsNoTracking()
                      join tipo in context.TiposModelo on modelo.TipoModeloId equals tipo.Id
                      where modelo.Ativo && tipos.Contains(modelo.TipoModeloId)
                      orderby modelo.Descricao, modelo.Id
                      select new ModeloResumoDTO { Id = modelo.Id, Descricao = modelo.Descricao, TipoModeloId = tipo.Id, TipoModelo = tipo.Descricao, Ativo = modelo.Ativo }).ToListAsync(ct);
    }

    public async Task<DadosImpressaoDTO> BuscarDadosAsync(SolicitarImpressaoDTO dados,
        Func<byte[]?, (DocumentoModeloDTO Documento, bool IncluirDescricao)> prepararModelo, CancellationToken ct = default)
    {
        var usuario = await ExigirGestaoModelosAsync(ct);
        var ids = dados.ExecucaoIds.Distinct().ToArray();
        await using var context = await Factory.CreateDbContextAsync(ct);
        await using var transacao = await context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var tipos = await TiposHistorico(context, ct);
        var modelos = context.ModelosRelatorio.AsNoTracking().Where(m => m.Ativo && tipos.Contains(m.TipoModeloId));
        if (dados.ModeloId.HasValue) modelos = modelos.Where(m => m.Id == dados.ModeloId.Value);
        var disponiveis = await modelos.OrderBy(m => m.Id).Select(m => m.Id).Take(2).ToListAsync(ct);
        if (disponiveis.Count == 0) throw new ExcecaoNegocio(ErroNegocio.Validacao, "Nenhum modelo ativo de Histórico Execução foi encontrado. Cadastre ou ative um modelo antes de imprimir.");
        if (disponiveis.Count > 1) throw new ExcecaoNegocio(ErroNegocio.Validacao, "Há mais de um modelo ativo. Selecione o modelo que deseja imprimir.");
        var modeloId = disponiveis[0];
        var modelo = await (from m in context.ModelosRelatorio.AsNoTracking() join t in context.TiposModelo on m.TipoModeloId equals t.Id where m.Id == modeloId
                            select new ModeloRelatorioDTO { Id = m.Id, Descricao = m.Descricao, TipoModeloId = t.Id, TipoModelo = t.Descricao, Ativo = m.Ativo, Texto = m.Texto }).SingleAsync(ct);
        var execucoes = await context.Execucoes.AsNoTracking().Where(e => ids.Contains(e.Id)).ToListAsync(ct);
        if (execucoes.Count != ids.Length) throw new ExcecaoNegocio(ErroNegocio.Conflito, "Uma ou mais execuções não estão mais disponíveis. Atualize o relatório antes de imprimir.");
        var atividadeIds = execucoes.Select(e => e.AtividadeId).Distinct().ToArray();
        var atividades = ConsultaAtividade.Filtrar(context.Atividades.AsNoTracking(), usuario).Where(a => atividadeIds.Contains(a.Id));
        ct.ThrowIfCancellationRequested();
        var (documento, incluirDescricao) = prepararModelo(modelo.Texto);
        if (incluirDescricao)
        {
            var tamanho = await atividades.SumAsync(a => (long?)(a.Descricao == null ? 0 : a.Descricao.Length), ct) ?? 0;
            if (tamanho > 40 * 1024 * 1024) throw new ExcecaoNegocio(ErroNegocio.Validacao, "Os documentos selecionados são muito grandes. Selecione menos execuções para imprimir.");
        }
        else
        {
            atividades = atividades.Select(a => new Atividade
            {
                Id = a.Id, Nome = a.Nome, Status = a.Status, DataCriacao = a.DataCriacao,
                DataFinalizacao = a.DataFinalizacao, ProjetoId = a.ProjetoId, Etapa = a.Etapa,
                UsuarioResponsavelId = a.UsuarioResponsavelId,
            });
        }
        var atividadesPorId = await atividades.ToDictionaryAsync(a => a.Id, ct);
        if (atividadesPorId.Count != atividadeIds.Length) throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Uma ou mais atividades não estão disponíveis para impressão.");
        var projetoIds = atividadesPorId.Values.Where(a => a.ProjetoId.HasValue).Select(a => a.ProjetoId!.Value).Distinct().ToArray();
        var projetos = await context.Projetos.AsNoTracking().Where(p => projetoIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, ct);
        var pessoasIds = execucoes.Where(e => e.UsuarioId.HasValue).Select(e => e.UsuarioId!.Value).Concat(atividadesPorId.Values.Where(a => a.UsuarioResponsavelId.HasValue).Select(a => a.UsuarioResponsavelId!.Value)).Append(usuario.Id).Distinct().ToArray();
        var pessoas = await (from pessoa in context.Usuarios.AsNoTracking() join tipo in context.TiposUsuario on pessoa.TipoUsuarioId equals tipo.Id where pessoasIds.Contains(pessoa.Id)
                             select new UsuarioDTO { Id = pessoa.Id, Nome = pessoa.Nome, Logon = pessoa.Logon, TipoUsuarioId = tipo.Id, TipoUsuario = tipo.Tipo }).ToDictionaryAsync(p => p.Id, ct);
        if (!pessoas.TryGetValue(usuario.Id, out var emissor)) throw new ExcecaoNegocio(ErroNegocio.NaoAutenticado, "O usuário conectado não está mais disponível.");
        var porId = execucoes.ToDictionary(e => e.Id);
        var registros = ids.Select(id =>
        {
            var execucao = porId[id]; var atividade = atividadesPorId[execucao.AtividadeId];
            return new RegistroImpressaoDTO(execucao, atividade, atividade.ProjetoId.HasValue ? projetos.GetValueOrDefault(atividade.ProjetoId.Value) : null,
                execucao.UsuarioId.HasValue ? pessoas.GetValueOrDefault(execucao.UsuarioId.Value)?.Nome ?? "Autoria não registrada" : "Autoria não registrada",
                atividade.UsuarioResponsavelId.HasValue ? pessoas.GetValueOrDefault(atividade.UsuarioResponsavelId.Value)?.Nome ?? "Sem responsável" : "Sem responsável");
        }).ToArray();
        await transacao.CommitAsync(ct);
        return new(modelo, documento, emissor, registros);
    }

    private static async Task<int[]> TiposHistorico(JustDoTheWorkDbContext context, CancellationToken ct)
    {
        var tipos = await context.TiposModelo.AsNoTracking().Select(t => new { t.Id, t.Descricao }).ToListAsync(ct);
        return tipos.Where(t => Normalizar(t.Descricao) is "HISTORICO EXECUCAO" or "HISTORICO DE EXECUCAO" or "HISTORICO DE EXECUCOES" or "HISTORICO EXECUCOES").Select(t => t.Id).ToArray();
    }
    private static string Normalizar(string valor) => string.Concat(valor.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)).Normalize(NormalizationForm.FormC).Trim().ToUpperInvariant();
}
