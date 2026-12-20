using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Application.Abstractions.Persistence;

// Válida apenas durante EmTransacaoAsync; não expõe DbContext, SQL ou IQueryable.
public interface ITransacaoAtividade
{
    Task<Atividade?> BuscarParaAlterarAsync(int id, UsuarioSessaoDTO usuario, CancellationToken ct);
    Task<bool> ProjetoExisteAsync(int id, CancellationToken ct);
    Task<bool> ResponsavelValidoAsync(int id, string tipoEsperado, CancellationToken ct);
    Task<bool> TemExecucoesAsync(int atividadeId, CancellationToken ct);
    Task<bool> TemExecucaoAbertaAsync(int atividadeId, CancellationToken ct);
    Task<int?> UltimoDesenvolvedorAsync(int atividadeId, CancellationToken ct);
    Task<IReadOnlyList<Execucao>> ExecucoesAbertasAsync(int atividadeId, CancellationToken ct);
    void AdicionarAtividade(Atividade atividade);
    void RemoverAtividade(Atividade atividade);
    void AdicionarExecucao(Execucao execucao);
}
