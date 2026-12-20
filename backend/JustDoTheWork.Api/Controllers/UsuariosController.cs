using Aplicacao = JustDoTheWork.Application.Services.UsuarioService;
using JustDoTheWork.Api.Contracts;
using JustDoTheWork.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/usuarios")]
public sealed class UsuariosController(Aplicacao usuarios) : ApiControllerBase
{
    [HttpGet]
    public Task<ActionResult<ResultadoPaginadoDTO<UsuarioDTO>>> Pesquisar([FromQuery] FiltroPesquisaUsuarioDTO filtro, CancellationToken ct)
        => ExecutarAsync<ResultadoPaginadoDTO<UsuarioDTO>>(async () => Ok(await usuarios.PesquisarAsync(filtro, ct)));
    [HttpGet("{id:int}")]
    public Task<ActionResult<UsuarioDTO>> BuscarPorId(int id, CancellationToken ct)
        => ExecutarAsync<UsuarioDTO>(async () => Ok(await usuarios.BuscarPorIdAsync(id, ct)));
    [HttpGet("selecao")]
    public Task<ActionResult<IReadOnlyList<UsuarioSelecaoDTO>>> PesquisarPorTipo([FromQuery] string tipo, CancellationToken ct)
        => ExecutarAsync<IReadOnlyList<UsuarioSelecaoDTO>>(async () => Ok(await usuarios.PesquisarPorTipoAsync(tipo, ct)));
    [HttpPost]
    public Task<ActionResult<RecursoCriadoResponse>> Incluir([FromBody] CriarUsuarioDTO dados, CancellationToken ct)
        => ExecutarAsync<RecursoCriadoResponse>(async () =>
        {
            var id = await usuarios.InclusaoAsync(dados, ct);
            return CreatedAtAction(nameof(BuscarPorId), new { id }, new RecursoCriadoResponse(id));
        });
    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, [FromBody] EditarUsuarioDTO dados, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await usuarios.EdicaoAsync(id, dados, ct);
            return NoContent();
        });
    [HttpDelete("{id:int}")]
    public Task<IActionResult> Excluir(int id, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await usuarios.ExclusaoAsync(id, ct);
            return NoContent();
        });
}
