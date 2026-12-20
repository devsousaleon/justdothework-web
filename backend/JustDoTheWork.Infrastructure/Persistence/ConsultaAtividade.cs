using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Security;
using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Infrastructure.Persistence;

public static class ConsultaAtividade
{
    public static IQueryable<Atividade> Filtrar(IQueryable<Atividade> atividades, UsuarioSessaoDTO? usuario)
        => atividades.Where(AcessoAtividade.CriarFiltro(usuario));
}
