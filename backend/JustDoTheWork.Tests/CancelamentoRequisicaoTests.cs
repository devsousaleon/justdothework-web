using JustDoTheWork.Api;
using JustDoTheWork.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class CancelamentoRequisicaoTests
{
    [Fact]
    public async Task FactoryRetornaTaskCanceladaSemCriarContextoOuLancarSincronamente()
    {
        var factory = new JustDoTheWorkDbContextFactory(null);
        using var cancelamento = new CancellationTokenSource();
        cancelamento.Cancel();

        var tarefa = factory.CreateDbContextAsync(cancelamento.Token);

        Assert.True(tarefa.IsCanceled);
        var erro = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => tarefa);
        Assert.Equal(cancelamento.Token, erro.CancellationToken);
        Assert.Throws<ConfiguracaoBancoException>(() => factory.CreateDbContext());
    }

    [Fact]
    public async Task RequisicaoJaCanceladaNaoExecutaProximaEtapa()
    {
        var context = new DefaultHttpContext { RequestAborted = new CancellationToken(true) };
        var executou = false;
        var middleware = new CancelamentoRequisicaoMiddleware(_ =>
        {
            executou = true;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        Assert.False(executou);
        Assert.Equal(StatusCodes.Status499ClientClosedRequest, context.Response.StatusCode);
        Assert.Equal(0, context.Response.Body.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancelamentoDuranteConsultaEncerraRequisicaoSemPropagarExcecao(bool respostaIniciada)
    {
        using var cancelamento = new CancellationTokenSource();
        var context = new DefaultHttpContext { RequestAborted = cancelamento.Token };
        if (respostaIniciada) context.Features.Set<IHttpResponseFeature>(new RespostaIniciada());
        var middleware = new CancelamentoRequisicaoMiddleware(async _ =>
        {
            // Simula o cancelamento enquanto o banco aguarda uma operação de I/O.
            var consulta = Task.Delay(Timeout.Infinite, cancelamento.Token);
            cancelamento.Cancel();
            await consulta;
        });

        await middleware.InvokeAsync(context);

        Assert.Equal(respostaIniciada ? StatusCodes.Status200OK : StatusCodes.Status499ClientClosedRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task CancelamentoSemAbandonoDaRequisicaoContinuaSendoErro()
    {
        var erro = new OperationCanceledException(new CancellationToken(true));
        var middleware = new CancelamentoRequisicaoMiddleware(_ => Task.FromException(erro));

        Assert.Same(erro, await Assert.ThrowsAsync<OperationCanceledException>(() => middleware.InvokeAsync(new DefaultHttpContext())));
    }

    [Fact]
    public async Task ErroRealContinuaPropagandoMesmoSeRequisicaoForCancelada()
    {
        using var cancelamento = new CancellationTokenSource();
        var context = new DefaultHttpContext { RequestAborted = cancelamento.Token };
        var erro = new InvalidOperationException("Falha real");
        var middleware = new CancelamentoRequisicaoMiddleware(_ =>
        {
            cancelamento.Cancel();
            return Task.FromException(erro);
        });

        Assert.Same(erro, await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context)));
    }

    [Fact]
    public async Task RequisicaoAtivaExecutaNormalmenteEPreservaResposta()
    {
        var context = new DefaultHttpContext();
        var middleware = new CancelamentoRequisicaoMiddleware(async atual =>
        {
            atual.Response.StatusCode = StatusCodes.Status201Created;
            atual.Response.Body = new MemoryStream();
            await atual.Response.WriteAsync("Resposta normal");
        });

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status201Created, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        Assert.Equal("Resposta normal", await new StreamReader(context.Response.Body).ReadToEndAsync());
    }

    private sealed class RespostaIniciada : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }
}
