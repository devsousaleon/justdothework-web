using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence.Repositories;

public sealed class AutenticacaoRepository(IDbContextFactory<JustDoTheWorkDbContext> factory) : IAutenticacaoRepository
{
    public async Task<CredencialUsuarioDTO?> BuscarCredencialAsync(string logon, CancellationToken ct = default)
    {
        await using var context = await factory.CreateDbContextAsync(ct);
        var registros = await (from usuario in context.Usuarios.AsNoTracking()
                               join tipo in context.TiposUsuario.AsNoTracking() on usuario.TipoUsuarioId equals tipo.Id
                               where usuario.Logon == logon
                               select new { usuario.Id, usuario.Nome, usuario.Senha, usuario.TipoUsuarioId, tipo.Tipo })
            .Take(2).ToListAsync(ct);
        // Logons ambíguos de uma base legada não selecionam arbitrariamente uma conta.
        if (registros.Count != 1) return null;
        var registro = registros[0];
        return new(new UsuarioSessaoDTO { Id = registro.Id, Nome = registro.Nome,
            TipoUsuarioId = registro.TipoUsuarioId, TipoUsuario = registro.Tipo }, registro.Senha);
    }
}
