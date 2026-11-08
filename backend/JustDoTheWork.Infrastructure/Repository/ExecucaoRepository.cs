using JustDoTheWork.DTO;
using JustDoTheWork.Entity;
using JustDoTheWork.Entity.DatabaseClasses;
using JustDoTheWork.Infrastructure.InterfaceRepository;
using JustDoTheWork.Infrastructure.Seguranca;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Infrastructure.Repository;

public sealed class ExecucaoRepository(IDbContextFactory<JustDoTheWorkDbContext> factory, IUsuarioAtual usuarioAtual)
    : RepositoryBase(factory, usuarioAtual), IExecucaoRepository
{
    private static IQueryable<ExecucaoDTO> Consulta(JustDoTheWorkDbContext context, UsuarioSessaoDTO usuario)
    {
        var consulta = context.Execucoes.AsNoTracking();
        if (!usuario.EhTechLead && !string.Equals(usuario.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase))
            consulta = consulta.Where(execucao => execucao.UsuarioId == usuario.Id ||
                (execucao.UsuarioId == null && context.Atividades.Any(atividade => atividade.Id == execucao.AtividadeId && atividade.UsuarioResponsavelId == usuario.Id)));
        if (usuario.Id <= 0 || !FluxoAtividade.TipoUsuarioValido(usuario.TipoUsuario)) consulta = consulta.Where(execucao => false);
        return consulta
            .Select(execucao => new ExecucaoDTO { Id = execucao.Id, AtividadeId = execucao.AtividadeId, DataInicio = execucao.DataInicio, DataFim = execucao.DataFim,
                Atividade = context.Atividades.Where(a => a.Id == execucao.AtividadeId).Select(a => a.Nome).FirstOrDefault() ?? "Atividade indisponível",
                UsuarioId = execucao.UsuarioId, Etapa = execucao.Etapa,
                Usuario = context.Usuarios.Where(u => u.Id == execucao.UsuarioId).Select(u => u.Nome).FirstOrDefault() ?? "Autoria não registrada" });
    }

    public async Task<ResultadoPaginadoDTO<ExecucaoDTO>> PesquisarAsync(FiltroPesquisaExecucaoDTO filtro, CancellationToken ct = default)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        var consulta = Consulta(context, usuario);
        if (filtro.AtividadeId.HasValue) consulta = consulta.Where(execucao => execucao.AtividadeId == filtro.AtividadeId);
        if (filtro.ProjetoId.HasValue) consulta = consulta.Where(execucao => context.Atividades.Any(a => a.Id == execucao.AtividadeId && a.ProjetoId == filtro.ProjetoId));
        if (filtro.UsuarioId.HasValue) consulta = consulta.Where(execucao => execucao.UsuarioId == filtro.UsuarioId);
        if (filtro.Etapa.HasValue) consulta = consulta.Where(execucao => execucao.Etapa == filtro.Etapa);
        if (filtro.DataInicio.HasValue)
        {
            var inicio = filtro.DataInicio.Value.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(execucao => execucao.DataInicio >= inicio);
        }
        if (filtro.DataFim.HasValue)
        {
            // Usa limite exclusivo do dia seguinte sem perder frações de segundo do datetime.
            if (filtro.DataFim.Value == DateOnly.MaxValue) consulta = consulta.Where(execucao => execucao.DataFim != null);
            else
            {
                var fimExclusivo = filtro.DataFim.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                consulta = consulta.Where(execucao => execucao.DataFim < fimExclusivo);
            }
        }
        return await PaginarAsync(consulta.OrderByDescending(execucao => execucao.DataInicio).ThenByDescending(execucao => execucao.Id), filtro, ct);
    }

    public async Task<IReadOnlyList<UsuarioSelecaoDTO>> UsuariosParaFiltroAsync(CancellationToken ct = default)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        // Lista apenas autores dos períodos acessíveis; não concede acesso ao cadastro de usuários.
        return await Consulta(context, usuario).Where(e => e.UsuarioId.HasValue)
            .Select(e => new { Id = e.UsuarioId!.Value, Nome = e.Usuario }).Distinct()
            .OrderBy(u => u.Nome).ThenBy(u => u.Id).Select(u => new UsuarioSelecaoDTO(u.Id, u.Nome)).ToListAsync(ct);
    }

    public async Task<ExecucaoDTO?> BuscarPorIdAsync(int id, CancellationToken ct = default)
    {
        var usuario = await UsuarioAtual.ObterAsync(ct);
        await using var context = await Factory.CreateDbContextAsync(ct);
        return await Consulta(context, usuario).SingleOrDefaultAsync(execucao => execucao.Id == id, ct);
    }

    // A atividade fornece o contexto transacional e efetua um único SaveChanges para ambos os registros.
    public async Task IniciarNoContextoAsync(JustDoTheWorkDbContext context, int atividadeId, int usuarioId, EtapaAtividade etapa, DateTime agora, CancellationToken ct)
    {
        if (await context.Execucoes.AnyAsync(execucao => execucao.AtividadeId == atividadeId && execucao.DataFim == null, ct))
            throw new ExcecaoNegocio(ErroNegocio.Conflito, "A atividade já possui uma execução em andamento.");
        context.Execucoes.Add(new Execucao { AtividadeId = atividadeId, UsuarioId = usuarioId, Etapa = etapa, DataInicio = agora });
    }

    public async Task EncerrarNoContextoAsync(JustDoTheWorkDbContext context, int atividadeId, DateTime agora, CancellationToken ct)
    {
        var abertas = await context.Execucoes.Where(execucao => execucao.AtividadeId == atividadeId && execucao.DataFim == null).ToListAsync(ct);
        foreach (var execucao in abertas) execucao.DataFim = agora;
    }
}
