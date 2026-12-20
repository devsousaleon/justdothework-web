using Aplicacao = JustDoTheWork.Application.Services.ProjetoService;
using JustDoTheWork.Api.Contracts;
using JustDoTheWork.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/projetos")]
public sealed class ProjetosController(Aplicacao projetos) : ApiControllerBase
{
    [HttpGet]
    public Task<ActionResult<ResultadoPaginadoDTO<ProjetoDTO>>> Pesquisar([FromQuery] FiltroPesquisaProjetoDTO filtro, CancellationToken ct)
        => ExecutarAsync<ResultadoPaginadoDTO<ProjetoDTO>>(async () => Ok(await projetos.PesquisarAsync(filtro, ct)));
    [HttpGet("{id:int}")]
    public Task<ActionResult<ProjetoDTO>> BuscarPorId(int id, CancellationToken ct)
        => ExecutarAsync<ProjetoDTO>(async () => Ok(await projetos.BuscarPorIdAsync(id, ct)));
    [HttpPost]
    public Task<ActionResult<RecursoCriadoResponse>> Incluir([FromBody] SalvarProjetoDTO dados, CancellationToken ct)
        => ExecutarAsync<RecursoCriadoResponse>(async () =>
        {
            var id = await projetos.InclusaoAsync(dados, ct);
            return CreatedAtAction(nameof(BuscarPorId), new { id }, new RecursoCriadoResponse(id));
        });
    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, [FromBody] SalvarProjetoDTO dados, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await projetos.EdicaoAsync(id, dados, ct);
            return NoContent();
        });
    [HttpDelete("{id:int}")]
    public Task<IActionResult> Excluir(int id, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await projetos.ExclusaoAsync(id, ct);
            return NoContent();
        });
}
