using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence;

internal sealed class TransacaoAtividade(JustDoTheWorkDbContext context) : ITransacaoAtividade
{
    public Task<Atividade?> BuscarParaAlterarAsync(int id, UsuarioSessaoDTO usuario, CancellationToken ct)
    {
        // Mantém a reserva da mesma tarefa até o commit, inclusive na fila compartilhada.
        var origem = context.Database.IsSqlServer()
            ? context.Atividades.FromSqlInterpolated($"SELECT * FROM dbo.Atividade WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}")
            : context.Atividades.AsQueryable();
        return ConsultaAtividade.Filtrar(origem, usuario).SingleOrDefaultAsync(atividade => atividade.Id == id, ct);
    }

    public Task<bool> ProjetoExisteAsync(int id, CancellationToken ct)
        => context.Projetos.AnyAsync(projeto => projeto.Id == id, ct);

    public Task<bool> ResponsavelValidoAsync(int id, string tipoEsperado, CancellationToken ct)
        => (from usuario in context.Usuarios
            join tipo in context.TiposUsuario on usuario.TipoUsuarioId equals tipo.Id
            where usuario.Id == id && tipo.Tipo.ToUpper() == tipoEsperado
            select usuario.Id).AnyAsync(ct);

    public Task<bool> TemExecucoesAsync(int atividadeId, CancellationToken ct)
        => context.Execucoes.AnyAsync(execucao => execucao.AtividadeId == atividadeId, ct);

    public Task<bool> TemExecucaoAbertaAsync(int atividadeId, CancellationToken ct)
        => context.Execucoes.AnyAsync(execucao => execucao.AtividadeId == atividadeId && execucao.DataFim == null, ct);

    public Task<int?> UltimoDesenvolvedorAsync(int atividadeId, CancellationToken ct)
        => context.Execucoes.Where(execucao => execucao.AtividadeId == atividadeId && execucao.Etapa == EtapaAtividade.Desenvolvedor && execucao.UsuarioId != null && execucao.DataFim != null)
            .OrderByDescending(execucao => execucao.DataFim).ThenByDescending(execucao => execucao.Id)
            .Select(execucao => execucao.UsuarioId).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Execucao>> ExecucoesAbertasAsync(int atividadeId, CancellationToken ct)
        => await context.Execucoes.Where(execucao => execucao.AtividadeId == atividadeId && execucao.DataFim == null).ToListAsync(ct);

    public void AdicionarAtividade(Atividade atividade) => context.Atividades.Add(atividade);
    public void RemoverAtividade(Atividade atividade) => context.Atividades.Remove(atividade);
    public void AdicionarExecucao(Execucao execucao) => context.Execucoes.Add(execucao);
}
