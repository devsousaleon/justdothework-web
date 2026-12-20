using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Abstractions.Security;

public interface IUsuarioAtual
{
    Task<UsuarioSessaoDTO> ObterAsync(CancellationToken cancellationToken = default);
}
