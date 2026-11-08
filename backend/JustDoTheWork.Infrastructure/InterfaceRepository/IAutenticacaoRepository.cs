using JustDoTheWork.DTO;

namespace JustDoTheWork.Infrastructure.InterfaceRepository;

public interface IAutenticacaoRepository
{
    Task<CredencialUsuarioDTO?> BuscarCredencialAsync(string logon, CancellationToken ct = default);
}
