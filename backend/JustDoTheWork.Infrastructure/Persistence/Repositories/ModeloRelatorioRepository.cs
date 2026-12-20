using System.Security.Cryptography;
using System.Text;
using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence.Repositories;

public sealed class ModeloRelatorioRepository(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual)
    : RepositoryBase(factory, usuarioAtual), IModeloRelatorioRepository
{
    public async Task<ResultadoPaginadoDTO<ModeloResumoDTO>> PesquisarAsync(FiltroModeloDTO filtro, CancellationToken ct = default)
    {
        await ExigirGestaoModelosAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var consulta = context.ModelosRelatorio.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filtro.Nome)) consulta = consulta.Where(m => m.Descricao.Contains(filtro.Nome.Trim()));
        if (filtro.Ativo.HasValue) consulta = consulta.Where(m => m.Ativo == filtro.Ativo.Value);
        if (filtro.TipoModeloId.HasValue) consulta = consulta.Where(m => m.TipoModeloId == filtro.TipoModeloId.Value);
        var resultado = from modelo in consulta
                        join tipo in context.TiposModelo on modelo.TipoModeloId equals tipo.Id
                        orderby modelo.Descricao, modelo.Id
                        select new ModeloResumoDTO { Id = modelo.Id, Descricao = modelo.Descricao, TipoModeloId = tipo.Id, TipoModelo = tipo.Descricao, Ativo = modelo.Ativo };
        return await PaginarAsync(resultado, filtro, ct);
    }

    public async Task<ModeloRelatorioDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        await ExigirGestaoModelosAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var dados = await (from modelo in context.ModelosRelatorio.AsNoTracking()
                           join tipo in context.TiposModelo on modelo.TipoModeloId equals tipo.Id
                           where modelo.Id == id
                           select new ModeloRelatorioDTO { Id = modelo.Id, Descricao = modelo.Descricao, TipoModeloId = tipo.Id, TipoModelo = tipo.Descricao, Ativo = modelo.Ativo, Texto = modelo.Texto }).SingleOrDefaultAsync(ct);
        return dados is null ? null : dados with { Revisao = CalcularRevisao(dados.Id, dados.Descricao, dados.TipoModeloId, dados.Ativo, dados.Texto) };
    }

    public async Task<IReadOnlyList<TipoModeloDTO>> ObterTiposAsync(CancellationToken ct = default)
    {
        await ExigirGestaoModelosAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        return await context.TiposModelo.AsNoTracking().OrderBy(t => t.Descricao).ThenBy(t => t.Id).Select(t => new TipoModeloDTO(t.Id, t.Descricao)).ToListAsync(ct);
    }

    public async Task<int> IncluirAsync(DadosModeloDTO dados, CancellationToken ct = default)
    {
        await ExigirGestaoModelosAsync(ct);
        var modelo = new ModeloRelatorio { Descricao = dados.Descricao.Trim(), TipoModeloId = dados.TipoModeloId, Ativo = dados.Ativo, Texto = dados.Texto };
        await EmTransacaoAsync(async context =>
        {
            await ValidarTipo(context, dados.TipoModeloId, ct);
            context.ModelosRelatorio.Add(modelo);
            return true;
        }, ct);
        return modelo.Id;
    }

    public async Task EditarAsync(int id, EditarModeloDTO dados, CancellationToken ct = default)
    {
        await ExigirGestaoModelosAsync(ct);
        await EmTransacaoAsync(async context =>
        {
            var modelo = await CarregarParaAlterar(context, id, dados.Revisao, ct);
            await ValidarTipo(context, dados.TipoModeloId, ct);
            modelo.Descricao = dados.Descricao.Trim(); modelo.TipoModeloId = dados.TipoModeloId; modelo.Ativo = dados.Ativo; modelo.Texto = dados.Texto;
            return true;
        }, ct);
    }

    public async Task ExcluirAsync(int id, string revisao, CancellationToken ct = default)
    {
        await ExigirGestaoModelosAsync(ct);
        await EmTransacaoAsync(async context => { context.ModelosRelatorio.Remove(await CarregarParaAlterar(context, id, revisao, ct)); return true; }, ct);
    }

    private static async Task<ModeloRelatorio> CarregarParaAlterar(JustDoTheWorkDbContext context, int id, string revisao, CancellationToken ct)
    {
        var origem = context.Database.IsSqlServer() ? context.ModelosRelatorio.FromSqlInterpolated($"SELECT * FROM dbo.ModeloRelatorio WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}") : context.ModelosRelatorio.AsQueryable();
        var modelo = await origem.SingleOrDefaultAsync(m => m.Id == id, ct) ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Modelo de impressão não encontrado.");
        if (!string.Equals(revisao, CalcularRevisao(modelo.Id, modelo.Descricao, modelo.TipoModeloId, modelo.Ativo, modelo.Texto), StringComparison.Ordinal))
            throw new ExcecaoNegocio(ErroNegocio.Conflito, "O modelo foi alterado por outra pessoa. Recarregue a ficha antes de gravar ou excluir.");
        return modelo;
    }
    private static async Task ValidarTipo(JustDoTheWorkDbContext context, int id, CancellationToken ct)
    {
        if (!await context.TiposModelo.AnyAsync(t => t.Id == id, ct)) throw new ExcecaoNegocio(ErroNegocio.Validacao, "Selecione um tipo de modelo existente.");
    }
    public static string CalcularRevisao(int id, string nome, int tipo, bool ativo, byte[]? texto)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes($"{id}|{nome.Length}:{nome}|{tipo}|{ativo}|"));
        hash.AppendData(texto ?? []);
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
