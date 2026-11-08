using JustDoTheWork.Api.Contracts;
using JustDoTheWork.Controller;
using JustDoTheWork.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/modelos-impressao")]
public sealed class ModelosController(ModeloRelatorioController modelos) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<ResultadoPaginadoDTO<ModeloResumoDTO>>> Pesquisar([FromQuery] FiltroModeloDTO filtro, CancellationToken ct) => Ok(await modelos.PesquisarAsync(filtro, ct));
    [HttpGet("tipos")] public async Task<ActionResult<IReadOnlyList<TipoModeloDTO>>> Tipos(CancellationToken ct) => Ok(await modelos.TiposAsync(ct));
    [HttpGet("campos")] public async Task<ActionResult<IReadOnlyList<CampoModeloDTO>>> Campos(CancellationToken ct) => Ok(await modelos.CamposAsync(ct));
    [HttpGet("{id:int}")] public async Task<ActionResult<ModeloRelatorioDTO>> Buscar(int id, CancellationToken ct) => Ok(await modelos.BuscarPorIdAsync(id, ct));
    [HttpPost] public async Task<ActionResult<RecursoCriadoResponse>> Incluir(CriarModeloDTO dados, CancellationToken ct)
    { var id = await modelos.IncluirAsync(dados, ct); return CreatedAtAction(nameof(Buscar), new { id }, new RecursoCriadoResponse(id)); }
    [HttpPut("{id:int}")] public async Task<IActionResult> Editar(int id, EditarModeloDTO dados, CancellationToken ct) { await modelos.EditarAsync(id, dados, ct); return NoContent(); }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Excluir(int id, RevisaoModeloDTO dados, CancellationToken ct) { await modelos.ExcluirAsync(id, dados, ct); return NoContent(); }
}
