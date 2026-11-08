using JustDoTheWork.Api.Contracts;
using JustDoTheWork.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Aplicacao = JustDoTheWork.Controller.AtividadeController;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/atividades")]
public sealed class AtividadesController(Aplicacao atividades) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>>> Pesquisar([FromQuery] FiltroPesquisaAtividadeDTO filtro, CancellationToken ct)
        => Ok(await atividades.PesquisarAsync(filtro, ct));
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AtividadeDTO>> BuscarPorId(int id, CancellationToken ct) => Ok(await atividades.BuscarPorIdAsync(id, ct));
    [HttpPost]
    public async Task<ActionResult<RecursoCriadoResponse>> Incluir([FromBody] CriarAtividadeDTO dados, CancellationToken ct)
    {
        var id = await atividades.InclusaoAsync(dados, ct);
        return CreatedAtAction(nameof(BuscarPorId), new { id }, new RecursoCriadoResponse(id));
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Editar(int id, [FromBody] EditarAtividadeDTO dados, CancellationToken ct)
    {
        await atividades.EdicaoAsync(id, dados, ct);
        return NoContent();
    }
    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> AlterarStatus(int id, [FromBody] AlterarStatusAtividadeDTO dados, CancellationToken ct)
    {
        await atividades.AlterarStatusAsync(id, dados, ct);
        return NoContent();
    }
    [HttpPost("{id:int}/avancar-etapa")]
    public async Task<IActionResult> AvancarEtapa(int id, [FromBody] AvancarAtividadeDTO dados, CancellationToken ct)
    {
        await atividades.AvancarAtividadeAsync(id, dados, ct);
        return NoContent();
    }
    [HttpPost("{id:int}/devolver-desenvolvedor")]
    public async Task<IActionResult> DevolverDesenvolvedor(int id, [FromBody] DevolverDesenvolvedorDTO dados, CancellationToken ct)
    {
        await atividades.DevolverDesenvolvedorAsync(id, dados, ct);
        return NoContent();
    }
    [HttpPost("{id:int}/cancelar")]
    public async Task<IActionResult> Cancelar(int id, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
    {
        await atividades.CancelarAtividadeAsync(id, versao, ct);
        return NoContent();
    }
    [HttpPost("{id:int}/responsavel")]
    public async Task<IActionResult> VincularResponsavel(int id, [FromBody] VincularResponsavelDTO dados, CancellationToken ct)
    {
        await atividades.VincularResponsavelAsync(id, dados, ct);
        return NoContent();
    }
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Excluir(int id, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
    {
        await atividades.ExclusaoAsync(id, versao, ct);
        return NoContent();
    }
}
