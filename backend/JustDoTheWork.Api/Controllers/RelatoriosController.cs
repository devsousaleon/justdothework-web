using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/relatorios/execucoes")]
public sealed class RelatoriosController(RelatorioExecucaoService relatorios) : ApiControllerBase
{
    [HttpGet("modelos")]
    public Task<ActionResult<IReadOnlyList<ModeloResumoDTO>>> Modelos(CancellationToken ct)
        => ExecutarAsync<IReadOnlyList<ModeloResumoDTO>>(async () => Ok(await relatorios.ModelosAsync(ct)));
    [HttpPost("impressao")]
    public Task<ActionResult<ImpressaoExecucoesDTO>> Imprimir(SolicitarImpressaoDTO dados, CancellationToken ct)
        => ExecutarAsync<ImpressaoExecucoesDTO>(async () => Ok(await relatorios.PrepararAsync(dados, ct)));
}
