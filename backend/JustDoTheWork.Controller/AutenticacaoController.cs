using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Infrastructure.InterfaceRepository;

namespace JustDoTheWork.Controller;

public sealed class AutenticacaoController(IAutenticacaoRepository repository, ISenhaService senhas)
{
    private static readonly string HashAusente = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString(), workFactor: 12);

    public async Task<UsuarioSessaoDTO> EntrarAsync(EntrarDTO dados, CancellationToken ct = default)
    {
        ValidacaoDTO.Validar(dados);
        var credencial = await repository.BuscarCredencialAsync(dados.Logon.Trim(), ct);
        var valida = senhas.Verificar(dados.Senha, credencial?.HashSenha ?? HashAusente);
        if (!valida || credencial is null || !FluxoAtividade.TipoUsuarioValido(credencial.Usuario.TipoUsuario))
            throw new ExcecaoNegocio(ErroNegocio.NaoAutenticado, "Logon ou senha incorretos. Confira os dados e tente novamente.");
        return credencial.Usuario;
    }
}
