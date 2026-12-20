using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Validation;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.Services;

public sealed class AutenticacaoService(IAutenticacaoRepository repository, ISenhaService senhas)
{
    public async Task<UsuarioSessaoDTO> EntrarAsync(EntrarDTO dados, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(dados);
        var credencial = await repository.BuscarCredencialAsync(dados.Logon.Trim(), ct);
        var valida = senhas.Verificar(dados.Senha, credencial?.HashSenha);
        if (!valida || credencial is null || !FluxoAtividade.TipoUsuarioValido(credencial.Usuario.TipoUsuario))
            throw new ExcecaoNegocio(ErroNegocio.NaoAutenticado, "Logon ou senha incorretos. Confira os dados e tente novamente.");
        return credencial.Usuario;
    }
}
