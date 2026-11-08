using JustDoTheWork.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Aplicacao = JustDoTheWork.Controller.ExecucaoController;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Authorize, Route("api/v1/execucoes")]
public sealed class ExecucoesController(Aplicacao execucoes) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ResultadoPaginadoDTO<ExecucaoDTO>>> Pesquisar([FromQuery] FiltroPesquisaExecucaoDTO filtro, CancellationToken ct)
        => Ok(await execucoes.PesquisarAsync(filtro, ct));
    [HttpGet("usuarios")]
    public async Task<ActionResult<IReadOnlyList<UsuarioSelecaoDTO>>> Usuarios(CancellationToken ct) => Ok(await execucoes.UsuariosParaFiltroAsync(ct));
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExecucaoDTO>> BuscarPorId(int id, CancellationToken ct) => Ok(await execucoes.BuscarPorIdAsync(id, ct));
    [HttpPost("atividade/{atividadeId:int}/iniciar")]
    public async Task<IActionResult> Iniciar(int atividadeId, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
    {
        await execucoes.IniciarAsync(atividadeId, versao, ct);
        return NoContent();
    }
    [HttpPost("atividade/{atividadeId:int}/pausar")]
    public async Task<IActionResult> Pausar(int atividadeId, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
    {
        await execucoes.PausarAsync(atividadeId, versao, ct);
        return NoContent();
    }
    [HttpPost("atividade/{atividadeId:int}/encerrar")]
    public async Task<IActionResult> Encerrar(int atividadeId, [FromBody] VersaoAtividadeDTO versao, CancellationToken ct)
    {
        await execucoes.EncerrarAsync(atividadeId, versao, ct);
        return NoContent();
    }
}
