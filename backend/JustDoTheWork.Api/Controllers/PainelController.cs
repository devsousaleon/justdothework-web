using JustDoTheWork.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Aplicacao = JustDoTheWork.Controller.PainelController;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/painel")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PainelController(Aplicacao painel) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PainelDTO>> Obter(CancellationToken ct) => Ok(await painel.ObterAsync(ct));
}
