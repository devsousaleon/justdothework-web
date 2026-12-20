using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Abstractions.Persistence;

public interface IPainelRepository
{
    Task<PainelDTO> ObterAsync(CancellationToken ct = default);
}
