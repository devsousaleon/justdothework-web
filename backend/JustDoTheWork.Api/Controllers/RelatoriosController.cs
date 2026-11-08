using JustDoTheWork.Controller;
using JustDoTheWork.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/relatorios/execucoes")]
public sealed class RelatoriosController(RelatorioExecucaoController relatorios) : ControllerBase
{
    [HttpGet("modelos")] public async Task<ActionResult<IReadOnlyList<ModeloResumoDTO>>> Modelos(CancellationToken ct) => Ok(await relatorios.ModelosAsync(ct));
    [HttpPost("impressao")] public async Task<ActionResult<ImpressaoExecucoesDTO>> Imprimir(SolicitarImpressaoDTO dados, CancellationToken ct) => Ok(await relatorios.PrepararAsync(dados, ct));
}
