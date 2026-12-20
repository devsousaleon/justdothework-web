using JustDoTheWork.Api.Contracts;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/modelos-impressao")]
public sealed class ModelosController(ModeloRelatorioService modelos) : ApiControllerBase
{
    [HttpGet]
    public Task<ActionResult<ResultadoPaginadoDTO<ModeloResumoDTO>>> Pesquisar([FromQuery] FiltroModeloDTO filtro, CancellationToken ct)
        => ExecutarAsync<ResultadoPaginadoDTO<ModeloResumoDTO>>(async () => Ok(await modelos.PesquisarAsync(filtro, ct)));
    [HttpGet("tipos")]
    public Task<ActionResult<IReadOnlyList<TipoModeloDTO>>> Tipos(CancellationToken ct)
        => ExecutarAsync<IReadOnlyList<TipoModeloDTO>>(async () => Ok(await modelos.TiposAsync(ct)));
    [HttpGet("campos")]
    public Task<ActionResult<IReadOnlyList<CampoModeloDTO>>> Campos(CancellationToken ct)
        => ExecutarAsync<IReadOnlyList<CampoModeloDTO>>(async () => Ok(await modelos.CamposAsync(ct)));
    [HttpGet("{id:int}")]
    public Task<ActionResult<ModeloRelatorioDTO>> Buscar(int id, CancellationToken ct)
        => ExecutarAsync<ModeloRelatorioDTO>(async () => Ok(await modelos.BuscarPorIdAsync(id, ct)));
    [HttpPost]
    public Task<ActionResult<RecursoCriadoResponse>> Incluir(CriarModeloDTO dados, CancellationToken ct)
        => ExecutarAsync<RecursoCriadoResponse>(async () => { var id = await modelos.IncluirAsync(dados, ct); return CreatedAtAction(nameof(Buscar), new { id }, new RecursoCriadoResponse(id)); });
    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, EditarModeloDTO dados, CancellationToken ct)
        => ExecutarAsync(async () => { await modelos.EditarAsync(id, dados, ct); return NoContent(); });
    [HttpDelete("{id:int}")]
    public Task<IActionResult> Excluir(int id, RevisaoModeloDTO dados, CancellationToken ct)
        => ExecutarAsync(async () => { await modelos.ExcluirAsync(id, dados, ct); return NoContent(); });
}
