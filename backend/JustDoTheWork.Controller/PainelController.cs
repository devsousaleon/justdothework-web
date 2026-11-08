using JustDoTheWork.DTO;
using JustDoTheWork.Infrastructure.InterfaceRepository;

namespace JustDoTheWork.Controller;

public sealed class PainelController(IPainelRepository repository)
{
    public Task<PainelDTO> ObterAsync(CancellationToken ct = default) => repository.ObterAsync(ct);
}
