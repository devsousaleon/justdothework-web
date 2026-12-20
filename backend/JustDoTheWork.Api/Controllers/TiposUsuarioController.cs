using Aplicacao = JustDoTheWork.Application.Services.UsuarioService;
using JustDoTheWork.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/tipos-usuario")]
public sealed class TiposUsuarioController(Aplicacao usuarios) : ApiControllerBase
{
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<TipoUsuarioDTO>>> Pesquisar(CancellationToken ct)
        => ExecutarAsync<IReadOnlyList<TipoUsuarioDTO>>(async () => Ok(await usuarios.ObterTiposUsuarioAsync(ct)));
}
