using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Validation;

namespace JustDoTheWork.Application.Services;

public sealed class PainelService(IPainelRepository repository)
{
    public Task<PainelDTO> ObterAsync(CancellationToken ct = default) => repository.ObterAsync(ct);
}
