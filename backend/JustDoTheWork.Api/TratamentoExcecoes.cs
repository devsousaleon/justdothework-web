using JustDoTheWork.Entity;
using JustDoTheWork.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JustDoTheWork.Api;

public sealed class TratamentoExcecoes(IProblemDetailsService problemas, ILogger<TratamentoExcecoes> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = 499;
            return true;
        }
        var (status, mensagem) = exception switch
        {
            ExcecaoNegocio negocio => (negocio.Erro switch
            {
                ErroNegocio.Validacao => 400, ErroNegocio.NaoAutenticado => 401, ErroNegocio.AcessoNegado => 403,
                ErroNegocio.NaoEncontrado => 404, ErroNegocio.Conflito => 409, _ => 500,
            }, negocio.Message),
            DbUpdateConcurrencyException => (409, "O registro foi alterado por outro usuário. Atualize a consulta."),
            DbUpdateException { InnerException: SqlException { Number: 547 or 2601 or 2627 } } => (409, "A operação conflita com vínculos ou registros existentes."),
            SqlException { Number: 1205 } => (409, "O registro está sendo alterado em outra operação. Atualize a consulta e tente novamente."),
            ConfiguracaoBancoException => (503, "A conexão do banco não está configurada corretamente."),
            SqlException or DbUpdateException => (503, "Não foi possível concluir a operação no banco de dados."),
            _ => (500, "Não foi possível concluir a solicitação."),
        };
        if (status >= 500) logger.LogError(exception, "Falha no backend. Referência {TraceId}", context.TraceIdentifier);
        context.Response.StatusCode = status;
        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status, Title = mensagem, Extensions = { ["traceId"] = context.TraceIdentifier },
            },
        });
    }
}
