using System.Linq.Expressions;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;
using JustDoTheWork.Domain.Entities;

namespace JustDoTheWork.Application.Security;

public static class AcessoAtividade
{
    // A infraestrutura traduz esta política para SQL, antes da paginação.
    public static Expression<Func<Atividade, bool>> CriarFiltro(UsuarioSessaoDTO? usuario)
    {
        if (usuario is null || usuario.Id <= 0 || !FluxoAtividade.TipoUsuarioValido(usuario.TipoUsuario))
            return atividade => false;
        if (usuario.EhTechLead || string.Equals(usuario.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase))
            return atividade => true;
        var etapa = string.Equals(usuario.TipoUsuario, FluxoAtividade.Desenvolvedor, StringComparison.OrdinalIgnoreCase)
            ? EtapaAtividade.Desenvolvedor : EtapaAtividade.QATester;
        return atividade => atividade.Etapa == etapa &&
            ((atividade.Status == StatusAtividade.Pendente && (atividade.Etapa != EtapaAtividade.Desenvolvedor || !atividade.RetornoExclusivo || atividade.UsuarioResponsavelId == usuario.Id)) ||
             ((atividade.Status == StatusAtividade.Executando || atividade.Status == StatusAtividade.Pausado) && atividade.UsuarioResponsavelId == usuario.Id));
    }
}
