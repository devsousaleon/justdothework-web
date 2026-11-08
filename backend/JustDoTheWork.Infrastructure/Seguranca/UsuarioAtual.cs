using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Seguranca;

public interface IIdentidadeRequisicao { int? UsuarioId { get; } }
public interface IUsuarioAtual { Task<UsuarioSessaoDTO> ObterAsync(CancellationToken cancellationToken = default); }

// Scoped: nenhuma identidade ou permissão é compartilhada entre requisições.
public sealed class UsuarioAtual(IDbContextFactory<JustDoTheWorkDbContext> factory, IIdentidadeRequisicao identidade) : IUsuarioAtual
{
    private UsuarioSessaoDTO? _usuario;

    public async Task<UsuarioSessaoDTO> ObterAsync(CancellationToken cancellationToken = default)
    {
        if (_usuario is not null) return _usuario;
        if (identidade.UsuarioId is not > 0)
            throw new ExcecaoNegocio(ErroNegocio.NaoAutenticado, "É necessário entrar no sistema.");
        await using var context = await factory.CreateDbContextAsync(cancellationToken);
        var usuario = await (from u in context.Usuarios.AsNoTracking()
                            join tipo in context.TiposUsuario.AsNoTracking() on u.TipoUsuarioId equals tipo.Id
                            where u.Id == identidade.UsuarioId
                            select new UsuarioSessaoDTO { Id = u.Id, Nome = u.Nome, TipoUsuarioId = tipo.Id, TipoUsuario = tipo.Tipo })
            .SingleOrDefaultAsync(cancellationToken);
        if (usuario is null)
            throw new ExcecaoNegocio(ErroNegocio.NaoAutenticado, "A sessão não é mais válida. Entre novamente.");
        if (!FluxoAtividade.TipoUsuarioValido(usuario.TipoUsuario))
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "O usuário não possui um perfil válido no sistema.");
        return _usuario = usuario;
    }
}
