using JustDoTheWork.DTO;

namespace JustDoTheWork.Infrastructure.InterfaceRepository;

public interface IAtividadeRepository
{
    Task<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>> PesquisarAsync(FiltroPesquisaAtividadeDTO filtro, CancellationToken ct = default);
    Task<AtividadeDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default);
    Task<int> InclusaoAsync(CriarAtividadeDTO dados, CancellationToken ct = default);
    Task EdicaoAsync(int id, EditarAtividadeDTO dados, CancellationToken ct = default);
    Task AlterarStatusAsync(int id, AlterarStatusAtividadeDTO dados, CancellationToken ct = default);
    Task AvancarAtividadeAsync(int id, AvancarAtividadeDTO dados, CancellationToken ct = default);
    Task DevolverDesenvolvedorAsync(int id, DevolverDesenvolvedorDTO dados, CancellationToken ct = default);
    Task CancelarAtividadeAsync(int id, VersaoAtividadeDTO versao, CancellationToken ct = default);
    Task VincularResponsavelAsync(int id, VincularResponsavelDTO dados, CancellationToken ct = default);
    Task ExclusaoAsync(int id, VersaoAtividadeDTO versao, CancellationToken ct = default);
}
