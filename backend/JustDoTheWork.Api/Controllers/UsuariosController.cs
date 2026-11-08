using JustDoTheWork.Api.Contracts;
using JustDoTheWork.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Aplicacao = JustDoTheWork.Controller.UsuarioController;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/usuarios")]
public sealed class UsuariosController(Aplicacao usuarios) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResultadoPaginadoDTO<UsuarioDTO>>> Pesquisar([FromQuery] FiltroPesquisaUsuarioDTO filtro, CancellationToken ct)
        => Ok(await usuarios.PesquisarAsync(filtro, ct));
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioDTO>> BuscarPorId(int id, CancellationToken ct) => Ok(await usuarios.BuscarPorIdAsync(id, ct));
    [HttpGet("selecao")]
    public async Task<ActionResult<IReadOnlyList<UsuarioSelecaoDTO>>> PesquisarPorTipo([FromQuery] string tipo, CancellationToken ct)
        => Ok(await usuarios.PesquisarPorTipoAsync(tipo, ct));
    [HttpPost]
    public async Task<ActionResult<RecursoCriadoResponse>> Incluir([FromBody] CriarUsuarioDTO dados, CancellationToken ct)
    {
        var id = await usuarios.InclusaoAsync(dados, ct);
        return CreatedAtAction(nameof(BuscarPorId), new { id }, new RecursoCriadoResponse(id));
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Editar(int id, [FromBody] EditarUsuarioDTO dados, CancellationToken ct)
    {
        await usuarios.EdicaoAsync(id, dados, ct);
        return NoContent();
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id, CancellationToken ct)
    {
        await usuarios.ExclusaoAsync(id, ct);
        return NoContent();
    }
}
