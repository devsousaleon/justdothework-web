using JustDoTheWork.Api.Controllers;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using JustDoTheWork.Application.Services;
using JustDoTheWork.Infrastructure.Persistence;
using JustDoTheWork.Infrastructure.Persistence.Repositories;
using JustDoTheWork.Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class CancelamentoControllerTests
{
    [Fact]
    public async Task PesquisaDeUsuariosTrataCancelamentoDaSessaoAntesDeDevolverTaskAoMvc()
    {
        using var cancelamento = new CancellationTokenSource();
        var factory = new FactoryQueCancela(cancelamento);
        var usuarioAtual = new UsuarioAtual(factory, new IdentidadeTeste());
        var servico = new UsuarioService(new UsuarioRepository(factory, usuarioAtual), new SenhasNaoUtilizadas(), usuarioAtual);
        var controller = new UsuariosController(servico)
        {
            ControllerContext = new() { HttpContext = new DefaultHttpContext { RequestAborted = cancelamento.Token } },
        };

        // A factory cancela depois da entrada na ação, reproduzindo o await da imagem.
        var resultado = await controller.Pesquisar(new(), cancelamento.Token);

        Assert.Equal(StatusCodes.Status499ClientClosedRequest, Assert.IsType<StatusCodeResult>(resultado.Result).StatusCode);
        Assert.Equal(1, factory.Chamadas);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancelamentoEsperadoNaoEscapaDaAcaoTipadaOuSemConteudo(bool respostaIniciada)
    {
        var controller = new ControllerTeste();
        controller.HttpContext.RequestAborted = new CancellationToken(true);
        if (respostaIniciada) controller.HttpContext.Features.Set<IHttpResponseFeature>(new RespostaIniciada());

        var tipado = (await controller.Consultar(() => Task.FromCanceled<string>(controller.HttpContext.RequestAborted))).Result;
        var semConteudo = await controller.Gravar(() => Task.FromCanceled(controller.HttpContext.RequestAborted));

        if (respostaIniciada)
        {
            Assert.IsType<EmptyResult>(tipado);
            Assert.IsType<EmptyResult>(semConteudo);
        }
        else
        {
            Assert.Equal(StatusCodes.Status499ClientClosedRequest, Assert.IsType<StatusCodeResult>(tipado).StatusCode);
            Assert.Equal(StatusCodes.Status499ClientClosedRequest, Assert.IsType<StatusCodeResult>(semConteudo).StatusCode);
        }
    }

    [Fact]
    public async Task CancelamentoInternoComRequisicaoAtivaContinuaPropagando()
    {
        var controller = new ControllerTeste();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.Consultar(() => Task.FromCanceled<string>(new CancellationToken(true))));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => controller.Gravar(() => Task.FromCanceled(new CancellationToken(true))));
    }

    [Fact]
    public async Task ErroRealNaoEEscondidoMesmoComRequisicaoCancelada()
    {
        var controller = new ControllerTeste();
        controller.HttpContext.RequestAborted = new CancellationToken(true);
        var erro = new InvalidOperationException("Falha real");

        Assert.Same(erro, await Assert.ThrowsAsync<InvalidOperationException>(() => controller.Consultar(() => Task.FromException<string>(erro))));
        Assert.Same(erro, await Assert.ThrowsAsync<InvalidOperationException>(() => controller.Gravar(() => Task.FromException(erro))));
    }

    [Fact]
    public async Task RespostasNormaisDaConsultaEDaGravacaoContinuamIntactas()
    {
        var controller = new ControllerTeste();

        Assert.Equal("Dados", Assert.IsType<OkObjectResult>((await controller.Consultar(() => Task.FromResult("Dados"))).Result).Value);
        Assert.IsType<NoContentResult>(await controller.Gravar(() => Task.CompletedTask));
    }

    private sealed class ControllerTeste : ApiControllerBase
    {
        public ControllerTeste() => ControllerContext = new() { HttpContext = new DefaultHttpContext() };
        public Task<ActionResult<string>> Consultar(Func<Task<string>> consulta)
            => ExecutarAsync<string>(async () => Ok(await consulta()));
        public Task<IActionResult> Gravar(Func<Task> gravacao)
            => ExecutarAsync(async () => { await gravacao(); return NoContent(); });
    }

    private sealed class RespostaIniciada : HttpResponseFeature
    {
        public override bool HasStarted => true;
    }

    private sealed class IdentidadeTeste : IIdentidadeRequisicao
    {
        public int? UsuarioId => 404;
    }

    private sealed class SenhasNaoUtilizadas : ISenhaService
    {
        public string GerarHash(string senha) => throw new NotSupportedException();
        public bool Verificar(string senha, string? hash) => throw new NotSupportedException();
    }

    private sealed class FactoryQueCancela(CancellationTokenSource cancelamento) : IDbContextFactory<JustDoTheWorkDbContext>
    {
        public int Chamadas { get; private set; }
        public JustDoTheWorkDbContext CreateDbContext() => throw new NotSupportedException();
        public Task<JustDoTheWorkDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        {
            Chamadas++;
            cancelamento.Cancel();
            return Task.FromCanceled<JustDoTheWorkDbContext>(cancellationToken);
        }
    }
}
