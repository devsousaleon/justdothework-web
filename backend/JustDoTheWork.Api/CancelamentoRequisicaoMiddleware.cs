namespace JustDoTheWork.Api;

public sealed class CancelamentoRequisicaoMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (context.RequestAborted.IsCancellationRequested)
        {
            EncerrarRequisicao(context);
            return;
        }

        try
        {
            await next(context);
        }
        // Protege também cancelamentos fora das ações dos controllers.
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            EncerrarRequisicao(context);
        }
    }

    private static void EncerrarRequisicao(HttpContext context)
    {
        if (!context.Response.HasStarted)
            context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
    }
}
