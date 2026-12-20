using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence.Repositories;

public sealed class ProjetoRepository(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual)
    : RepositoryBase(factory, usuarioAtual), IProjetoRepository
{
    public async Task<ResultadoPaginadoDTO<ProjetoDTO>> PesquisarAsync(FiltroPesquisaProjetoDTO filtro, CancellationToken ct = default)
    {
        await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var projetos = context.Projetos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filtro.Nome)) projetos = projetos.Where(projeto => projeto.Nome.Contains(filtro.Nome.Trim()));
        return await PaginarAsync(projetos.OrderBy(projeto => projeto.Nome).ThenBy(projeto => projeto.Id)
            .Select(projeto => new ProjetoDTO(projeto.Id, projeto.Nome)), filtro, ct);
    }

    public async Task<ProjetoDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        return await context.Projetos.AsNoTracking().Where(projeto => projeto.Id == id)
            .Select(projeto => new ProjetoDTO(projeto.Id, projeto.Nome)).SingleOrDefaultAsync(ct);
    }

    public async Task<int> InclusaoAsync(SalvarProjetoDTO dados, CancellationToken ct = default)
    {
        await UsuarioAtual.ObterAsync(ct);
        var projeto = new Projeto { Nome = dados.Nome.Trim() };
        await EmTransacaoAsync(context => { context.Projetos.Add(projeto); return Task.FromResult(true); }, ct);
        return projeto.Id;
    }

    public async Task EdicaoAsync(int id, SalvarProjetoDTO dados, CancellationToken ct = default)
    {
        await UsuarioAtual.ObterAsync(ct);
        await EmTransacaoAsync(async context =>
        {
            var projeto = await context.Projetos.SingleOrDefaultAsync(projeto => projeto.Id == id, ct)
                ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Projeto não encontrado.");
            projeto.Nome = dados.Nome.Trim();
            return true;
        }, ct);
    }

    public async Task ExclusaoAsync(int id, CancellationToken ct = default)
    {
        await UsuarioAtual.ObterAsync(ct);
        await EmTransacaoAsync(async context =>
        {
            var projeto = await context.Projetos.SingleOrDefaultAsync(projeto => projeto.Id == id, ct)
                ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Projeto não encontrado.");
            if (await context.Atividades.AnyAsync(atividade => atividade.ProjetoId == id, ct))
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "O projeto possui atividades vinculadas e não pode ser excluído.");
            context.Projetos.Remove(projeto);
            return true;
        }, ct);
    }
}
