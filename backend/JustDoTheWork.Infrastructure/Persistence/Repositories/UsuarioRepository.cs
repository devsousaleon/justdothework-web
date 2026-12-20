using JustDoTheWork.Application.Abstractions.Persistence;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Persistence.Repositories;

public sealed class UsuarioRepository(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual)
    : RepositoryBase(factory, usuarioAtual), IUsuarioRepository
{
    private static readonly string[] TiposValidos = ["HISTORIADOR", "DESENVOLVEDOR", "QA TESTER", "TECH LEAD"];

    private static IQueryable<UsuarioDTO> Consulta(JustDoTheWorkDbContext context)
        => from usuario in context.Usuarios.AsNoTracking()
           join tipo in context.TiposUsuario.AsNoTracking() on usuario.TipoUsuarioId equals tipo.Id
           select new UsuarioDTO { Id = usuario.Id, Nome = usuario.Nome, Logon = usuario.Logon, TipoUsuarioId = tipo.Id, TipoUsuario = tipo.Tipo };

    public async Task<ResultadoPaginadoDTO<UsuarioDTO>> PesquisarAsync(FiltroPesquisaUsuarioDTO filtro, CancellationToken ct = default)
    {
        await ExigirTechLeadAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var consulta = Consulta(context);
        if (!string.IsNullOrWhiteSpace(filtro.Nome)) consulta = consulta.Where(usuario => usuario.Nome.Contains(filtro.Nome.Trim()));
        if (!string.IsNullOrWhiteSpace(filtro.Logon)) consulta = consulta.Where(usuario => usuario.Logon.Contains(filtro.Logon.Trim()));
        return await PaginarAsync(consulta.OrderBy(usuario => usuario.Nome).ThenBy(usuario => usuario.Id), filtro, ct);
    }

    public async Task<UsuarioDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        await ExigirTechLeadAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        return await Consulta(context).SingleOrDefaultAsync(usuario => usuario.Id == id, ct);
    }

    public async Task<IReadOnlyList<TipoUsuarioDTO>> ObterTiposUsuarioAsync(CancellationToken ct = default)
    {
        await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        return await context.TiposUsuario.AsNoTracking().Where(tipo => TiposValidos.Contains(tipo.Tipo.ToUpper()))
            .OrderBy(tipo => tipo.Tipo.ToUpper() == "HISTORIADOR" ? 0 : tipo.Tipo.ToUpper() == "DESENVOLVEDOR" ? 1 : tipo.Tipo.ToUpper() == "QA TESTER" ? 2 : 3)
            .ThenBy(tipo => tipo.Id).Select(tipo => new TipoUsuarioDTO(tipo.Id, tipo.Tipo)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<UsuarioSelecaoDTO>> PesquisarPorTipoAsync(string tipo, CancellationToken ct = default)
    {
        await UsuarioAtual.ObterAsync(ct);
        if (!FluxoAtividade.TipoUsuarioValido(tipo)) throw new ExcecaoNegocio(ErroNegocio.Validacao, "Informe um tipo de usuário válido.");
        await using var context = await Factory.CreateDbContextAsync(ct);
        var tipoNormalizado = tipo.ToUpperInvariant();
        return await (from usuario in context.Usuarios.AsNoTracking()
                      join perfil in context.TiposUsuario.AsNoTracking() on usuario.TipoUsuarioId equals perfil.Id
                      where perfil.Tipo.ToUpper() == tipoNormalizado
                      orderby usuario.Nome, usuario.Id
                      select new UsuarioSelecaoDTO(usuario.Id, usuario.Nome)).ToListAsync(ct);
    }

    public async Task<int> InclusaoAsync(Usuario usuario, CancellationToken ct = default)
    {
        await ExigirTechLeadAsync(ct);
        var salvo = await EmTransacaoAsync(async context =>
        {
            await ValidarCadastroAsync(context, 0, usuario.Logon, usuario.TipoUsuarioId, ct);
            context.Usuarios.Add(usuario);
            return usuario;
        }, ct);
        return salvo.Id;
    }

    public async Task EdicaoAsync(int id, DadosUsuarioDTO dados, string? senhaHash, CancellationToken ct = default)
    {
        await ExigirTechLeadAsync(ct);
        await EmTransacaoAsync(async context =>
        {
            var existente = await context.Usuarios.SingleOrDefaultAsync(usuario => usuario.Id == id, ct)
                ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Usuário não encontrado.");
            await ValidarCadastroAsync(context, id, dados.Logon, dados.TipoUsuarioId, ct);
            existente.Nome = dados.Nome.Trim();
            existente.Logon = dados.Logon.Trim();
            existente.TipoUsuarioId = dados.TipoUsuarioId;
            if (senhaHash is not null) existente.Senha = senhaHash;
            return true;
        }, ct);
    }

    public async Task ExclusaoAsync(int id, CancellationToken ct = default)
    {
        await ExigirTechLeadAsync(ct);
        await EmTransacaoAsync(async context =>
        {
            var usuario = await context.Usuarios.SingleOrDefaultAsync(usuario => usuario.Id == id, ct)
                ?? throw new ExcecaoNegocio(ErroNegocio.NaoEncontrado, "Usuário não encontrado.");
            if (await context.Atividades.AnyAsync(atividade => atividade.UsuarioResponsavelId == id || atividade.UltimoDesenvolvedorId == id, ct))
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "O usuário possui atividades vinculadas e não pode ser excluído.");
            if (await context.Execucoes.AnyAsync(execucao => execucao.UsuarioId == id, ct))
                throw new ExcecaoNegocio(ErroNegocio.Conflito, "O usuário possui execuções registradas e não pode ser excluído.");
            context.Usuarios.Remove(usuario);
            return true;
        }, ct);
    }

    private static async Task ValidarCadastroAsync(JustDoTheWorkDbContext context, int id, string logon, int tipoId, CancellationToken ct)
    {
        if (!await context.TiposUsuario.AnyAsync(tipo => tipo.Id == tipoId && TiposValidos.Contains(tipo.Tipo.ToUpper()), ct))
            throw new ExcecaoNegocio(ErroNegocio.Validacao, "Selecione um tipo de usuário existente e válido.");
        var logonNormalizado = logon.Trim();
        if (await context.Usuarios.AnyAsync(usuario => usuario.Id != id && usuario.Logon == logonNormalizado, ct))
            throw new ExcecaoNegocio(ErroNegocio.Conflito, "Este logon já está cadastrado.");
    }
}
