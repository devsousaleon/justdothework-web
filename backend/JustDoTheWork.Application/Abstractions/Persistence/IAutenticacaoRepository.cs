using JustDoTheWork.Application.DTOs;

namespace JustDoTheWork.Application.Abstractions.Persistence;

public interface IAutenticacaoRepository
{
    Task<CredencialUsuarioDTO?> BuscarCredencialAsync(string logon, CancellationToken ct = default);
}
