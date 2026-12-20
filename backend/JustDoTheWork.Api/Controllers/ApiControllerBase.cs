using Microsoft.AspNetCore.Mvc;

namespace JustDoTheWork.Api.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    // Trata a tarefa antes de devolvê-la ao MVC. Um middleware externo recebe a
    // exceção depois que ela já cruzou a fronteira assíncrona do depurador.
    protected async Task<ActionResult<T>> ExecutarAsync<T>(Func<Task<ActionResult<T>>> operacao)
    {
        try
        {
            return await operacao();
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return RequisicaoCancelada();
        }
    }

    protected async Task<IActionResult> ExecutarAsync(Func<Task<IActionResult>> operacao)
    {
        try
        {
            return await operacao();
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return RequisicaoCancelada();
        }
    }

    private ActionResult RequisicaoCancelada()
        => Response.HasStarted ? new EmptyResult() : StatusCode(StatusCodes.Status499ClientClosedRequest);
}
