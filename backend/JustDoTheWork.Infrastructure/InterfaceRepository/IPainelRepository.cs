using JustDoTheWork.DTO;

namespace JustDoTheWork.Infrastructure.InterfaceRepository;

public interface IPainelRepository
{
    Task<PainelDTO> ObterAsync(CancellationToken ct = default);
}
