using Aplicacao = JustDoTheWork.Application.Services.AtividadeService;
using JustDoTheWork.Api.Contracts;
using JustDoTheWork.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/atividades")]
public sealed class AtividadesController(Aplicacao atividades) : ApiControllerBase
{
    [HttpGet]
    public Task<ActionResult<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>>> Pesquisar([FromQuery] FiltroPesquisaAtividadeDTO filtro, CancellationToken ct)
        => ExecutarAsync<ResultadoPaginadoDTO<ResultadoPesquisaAtividadeDTO>>(async () => Ok(await atividades.PesquisarAsync(filtro, ct)));
    [HttpGet("{id:int}")]
    public Task<ActionResult<AtividadeDTO>> BuscarPorId(int id, CancellationToken ct)
        => ExecutarAsync<AtividadeDTO>(async () => Ok(await atividades.BuscarPorIdAsync(id, ct)));
    [HttpPost]
    public Task<ActionResult<RecursoCriadoResponse>> Incluir([FromBody] CriarAtividadeDTO dados, CancellationToken ct)
        => ExecutarAsync<RecursoCriadoResponse>(async () =>
        {
            var id = await atividades.InclusaoAsync(dados, ct);
            return CreatedAtAction(nameof(BuscarPorId), new { id }, new RecursoCriadoResponse(id));
        });
    [HttpPut("{id:int}")]
    public Task<IActionResult> Editar(int id, [FromBody] EditarAtividadeDTO dados, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await atividades.EdicaoAsync(id, dados, ct);
            return NoContent();
        });
    [HttpPost("{id:int}/status")]
    public Task<IActionResult> AlterarStatus(int id, [FromBody] AlterarStatusAtividadeDTO dados, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await atividades.AlterarStatusAsync(id, dados, ct);
            return NoContent();
        });
    [HttpPost("{id:int}/avancar-etapa")]
    public Task<IActionResult> AvancarEtapa(int id, [FromBody] AvancarAtividadeDTO dados, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await atividades.AvancarAtividadeAsync(id, dados, ct);
            return NoContent();
        });
    [HttpPost("{id:int}/devolver-desenvolvedor")]
    public Task<IActionResult> DevolverDesenvolvedor(int id, [FromBody] DevolverDesenvolvedorDTO dados, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await atividades.DevolverDesenvolvedorAsync(id, dados, ct);
            return NoContent();
        });
    [HttpPost("{id:int}/cancelar")]
    public Task<IActionResult> Cancelar(int id, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await atividades.CancelarAtividadeAsync(id, versao, ct);
            return NoContent();
        });
    [HttpPost("{id:int}/responsavel")]
    public Task<IActionResult> VincularResponsavel(int id, [FromBody] VincularResponsavelDTO dados, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await atividades.VincularResponsavelAsync(id, dados, ct);
            return NoContent();
        });
    [HttpDelete("{id:int}")]
    public Task<IActionResult> Excluir(int id, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await atividades.ExclusaoAsync(id, versao, ct);
            return NoContent();
        });
}
