using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence.Repositories;

public sealed class PainelRepository(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual)
    : RepositoryBase(factory, usuarioAtual), IPainelRepository
{
    public async Task<PainelDTO> ObterAsync(CancellationToken ct = default)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var visiveis = ConsultaAtividade.Filtrar(context.Atividades.AsNoTracking(), usuario);
        var tarefas = await (from atividade in visiveis
                             where atividade.Status == StatusAtividade.Pendente || atividade.Status == StatusAtividade.Executando || atividade.Status == StatusAtividade.Pausado
                             join projeto in context.Projetos.AsNoTracking() on atividade.ProjetoId equals projeto.Id into projetos
                             from projeto in projetos.DefaultIfEmpty()
                             join responsavel in context.Usuarios.AsNoTracking() on atividade.UsuarioResponsavelId equals responsavel.Id into responsaveis
                             from responsavel in responsaveis.DefaultIfEmpty()
                             orderby atividade.DataCriacao descending, atividade.Id descending
                             select new ResultadoPesquisaAtividadeDTO(atividade.Id, atividade.Nome, atividade.Status, atividade.ProjetoId,
                                 projeto == null ? "Sem projeto" : projeto.Nome, atividade.DataCriacao, atividade.Etapa,
                                 atividade.UsuarioResponsavelId, responsavel == null ? "Sem responsável" : responsavel.Nome)
                             { RetornoExclusivo = atividade.RetornoExclusivo }).ToListAsync(ct);
        // O gráfico usa a responsabilidade atual: Execucao legada não registra quem executou cada etapa.
        var proprias = visiveis.Where(a => a.UsuarioResponsavelId == usuario.Id);
        var foco = await (from atividade in proprias
                          join projeto in context.Projetos.AsNoTracking() on atividade.ProjetoId equals projeto.Id into projetos
                          from projeto in projetos.DefaultIfEmpty()
                          orderby atividade.Status == StatusAtividade.Executando descending,
                              atividade.Status == StatusAtividade.Pausado descending, atividade.Status == StatusAtividade.Pendente descending,
                              atividade.DataCriacao descending, atividade.Id descending
                          select new { atividade.ProjetoId, Nome = projeto == null ? "Sem projeto" : projeto.Nome }).FirstOrDefaultAsync(ct);
        if (foco is null) return new(tarefas, null);
        var situacoes = await proprias.Where(a => a.ProjetoId == foco.ProjetoId).GroupBy(a => a.Status)
            .Select(g => new ContagemStatusDTO(g.Key, g.Count())).ToListAsync(ct);
        return new(tarefas, new(foco.ProjetoId, foco.Nome, situacoes));
    }
}
