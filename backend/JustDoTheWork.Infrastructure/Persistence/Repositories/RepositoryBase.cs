using System.Data;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Security;
using JustDoTheWork.Domain;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence.Repositories;

public abstract class RepositoryBase(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual)
{
    protected IDbContextFactory<JustDoTheWorkDbContext> Factory { get; } = factory;
    protected IUsuarioAtual UsuarioAtual { get; } = usuarioAtual;

    protected async Task<UsuarioSessaoDTO> ExigirTechLeadAsync(CancellationToken ct)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        AutorizacaoUsuario.ExigirTechLead(usuario);
        return usuario;
    }

    protected async Task<UsuarioSessaoDTO> ExigirGestaoModelosAsync(CancellationToken ct)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        AutorizacaoUsuario.ExigirGestaoModelos(usuario);
        return usuario;
    }

    protected async Task<T> EmTransacaoAsync<T>(Func<JustDoTheWorkDbContext, Task<T>> operacao, CancellationToken ct)
    {
        await using var context = await Factory.CreateDbContextAsync(ct);
        await using var transacao = await context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var resultado = await operacao(context);
        await context.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
        return resultado;
    }

    protected static async Task<ResultadoPaginadoDTO<T>> PaginarAsync<T>(IQueryable<T> consulta, FiltroPaginadoDTO filtro, CancellationToken ct)
    {
        if (filtro.Pagina is < 1 or > 1_000_000 || filtro.TamanhoPagina is < 1 or > 100)
            throw new ExcecaoNegocio(ErroNegocio.Validacao, "Informe uma página válida e um tamanho entre 1 e 100.");
        var total = await consulta.CountAsync(ct);
        var itens = await consulta.Skip((filtro.Pagina - 1) * filtro.TamanhoPagina).Take(filtro.TamanhoPagina).ToListAsync(ct);
        return new(itens, total, filtro.Pagina, filtro.TamanhoPagina);
    }
}
