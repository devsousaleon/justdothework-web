using JustDoTheWork.Api.Contracts;
using JustDoTheWork.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Aplicacao = JustDoTheWork.Controller.ProjetoController;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/projetos")]
public sealed class ProjetosController(Aplicacao projetos) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResultadoPaginadoDTO<ProjetoDTO>>> Pesquisar([FromQuery] FiltroPesquisaProjetoDTO filtro, CancellationToken ct)
        => Ok(await projetos.PesquisarAsync(filtro, ct));
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjetoDTO>> BuscarPorId(int id, CancellationToken ct) => Ok(await projetos.BuscarPorIdAsync(id, ct));
    [HttpPost]
    public async Task<ActionResult<RecursoCriadoResponse>> Incluir([FromBody] SalvarProjetoDTO dados, CancellationToken ct)
    {
        var id = await projetos.InclusaoAsync(dados, ct);
        return CreatedAtAction(nameof(BuscarPorId), new { id }, new RecursoCriadoResponse(id));
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Editar(int id, [FromBody] SalvarProjetoDTO dados, CancellationToken ct)
    {
        await projetos.EdicaoAsync(id, dados, ct);
        return NoContent();
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id, CancellationToken ct)
    {
        await projetos.ExclusaoAsync(id, ct);
        return NoContent();
    }
}
