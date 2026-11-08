using System.Security.Claims;
using JustDoTheWork.Infrastructure.Seguranca;

namespace JustDoTheWork.Api;

public sealed class IdentidadeRequisicao(IHttpContextAccessor accessor) : IIdentidadeRequisicao
{
    public int? UsuarioId => accessor.HttpContext?.User.Identity?.IsAuthenticated == true &&
                            int.TryParse(accessor.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : null;
}
