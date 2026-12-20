using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.Concurrency;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence.Repositories;

public sealed class AtividadeRepository(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual) : RepositoryBase(factory, usuarioAtual), IAtividadeRepository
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

    Task<T> IAtividadeRepository.EmTransacaoAsync<T>(Func<ITransacaoAtividade, Task<T>> operacao, CancellationToken ct)
        => EmTransacaoAsync(context => operacao(new TransacaoAtividade(context)), ct);
}
