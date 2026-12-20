using Aplicacao = JustDoTheWork.Application.Services.ExecucaoService;
using JustDoTheWork.Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/execucoes")]
public sealed class ExecucoesController(Aplicacao execucoes) : ApiControllerBase
{
    [HttpGet]
    public Task<ActionResult<ResultadoPaginadoDTO<ExecucaoDTO>>> Pesquisar([FromQuery] FiltroPesquisaExecucaoDTO filtro, CancellationToken ct)
        => ExecutarAsync<ResultadoPaginadoDTO<ExecucaoDTO>>(async () => Ok(await execucoes.PesquisarAsync(filtro, ct)));
    [HttpGet("usuarios")]
    public Task<ActionResult<IReadOnlyList<UsuarioSelecaoDTO>>> Usuarios(CancellationToken ct)
        => ExecutarAsync<IReadOnlyList<UsuarioSelecaoDTO>>(async () => Ok(await execucoes.UsuariosParaFiltroAsync(ct)));
    [HttpGet("{id:int}")]
    public Task<ActionResult<ExecucaoDTO>> BuscarPorId(int id, CancellationToken ct)
        => ExecutarAsync<ExecucaoDTO>(async () => Ok(await execucoes.BuscarPorIdAsync(id, ct)));
    [HttpPost("atividade/{atividadeId:int}/iniciar")]
    public Task<IActionResult> Iniciar(int atividadeId, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await execucoes.IniciarAsync(atividadeId, versao, ct);
            return NoContent();
        });
    [HttpPost("atividade/{atividadeId:int}/pausar")]
    public Task<IActionResult> Pausar(int atividadeId, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await execucoes.PausarAsync(atividadeId, versao, ct);
            return NoContent();
        });
    [HttpPost("atividade/{atividadeId:int}/encerrar")]
    public Task<IActionResult> Encerrar(int atividadeId, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
        => ExecutarAsync(async () =>
        {
            await execucoes.EncerrarAsync(atividadeId, versao, ct);
            return NoContent();
        });
}
