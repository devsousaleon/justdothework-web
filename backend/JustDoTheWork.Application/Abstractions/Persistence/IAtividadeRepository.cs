using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Abstractions.Persistence;

public interface IAtividadeRepository
{
    Task<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>> PesquisarAsync(FiltroPesquisaAtividadeDTO filtro, CancellationToken ct = default);
    Task<AtividadeDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task<T> EmTransacaoAsync<T>(Func<ITransacaoAtividade, Task<T>> operacao, CancellationToken ct = default);
}
