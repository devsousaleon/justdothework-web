using JustDoTheWork.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Aplicacao = JustDoTheWork.Controller.UsuarioController;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/tipos-usuario")]
public sealed class TiposUsuarioController(Aplicacao usuarios) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TipoUsuarioDTO>>> Pesquisar(CancellationToken ct)
        => Ok(await usuarios.ObterTiposUsuarioAsync(ct));
}
