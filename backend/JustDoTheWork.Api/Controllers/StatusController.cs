using JustDoTheWork.Api.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/status")]
public sealed class StatusController : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Consulta a disponibilidade da API.")]
    public ActionResult<StatusApiResponse> Consultar()
    {
        return Ok(new StatusApiResponse("JustDoTheWork API", "online"));
    }
}
