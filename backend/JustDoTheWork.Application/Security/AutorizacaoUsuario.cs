using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Domain;

namespace JustDoTheWork.Application.Security;

public static class AutorizacaoUsuario
{
    public static void ExigirTechLead(UsuarioSessaoDTO usuario)
    {
        if (!usuario.EhTechLead)
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Somente o Tech Lead pode gerenciar usuários.");
    }

    public static void ExigirGestaoModelos(UsuarioSessaoDTO usuario)
    {
        if (!usuario.EhTechLead && !string.Equals(usuario.TipoUsuario, FluxoAtividade.Historiador, StringComparison.OrdinalIgnoreCase))
            throw new ExcecaoNegocio(ErroNegocio.AcessoNegado, "Seu perfil não possui acesso aos modelos e à impressão de relatórios.");
    }
}
