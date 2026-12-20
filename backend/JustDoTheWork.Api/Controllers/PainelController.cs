using Aplicacao = JustDoTheWork.Application.Services.PainelService;
using JustDoTheWork.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/painel")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PainelController(Aplicacao painel) : ApiControllerBase
{
    [HttpGet]
    public Task<ActionResult<PainelDTO>> Obter(CancellationToken ct)
        => ExecutarAsync<PainelDTO>(async () => Ok(await painel.ObterAsync(ct)));
}
