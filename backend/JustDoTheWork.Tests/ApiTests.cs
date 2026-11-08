using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JustDoTheWork.Api;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class ApiTests
{
    [Fact]
    public async Task StatusEOpenApiFuncionamEDadosExigemSessaoReal()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Development").ConfigureServices(services => services.AddDataProtection().UseEphemeralDataProtectionProvider()));
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/status")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/antiforgery")).StatusCode);
        foreach (var rota in new[] { "usuarios", "atividades", "projetos", "execucoes", "tipos-usuario", "painel", "autenticacao/sessao" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/v1/{rota}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/projetos", new { nome = "Não deve gravar" })).StatusCode);
        using var documento = JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var caminhos = documento.RootElement.GetProperty("paths");
        Assert.True(caminhos.TryGetProperty("/api/v1/atividades/{id}/avancar-etapa", out _));
        Assert.True(caminhos.TryGetProperty("/api/v1/execucoes/atividade/{atividadeId}/iniciar", out _));
        Assert.DoesNotContain(caminhos.EnumerateObject(), caminho => caminho.Name.Contains("InclusaoAsync", StringComparison.Ordinal));
    }

    [Fact]
    public void IdentidadeNaoAceitaIdOuPerfilEmCabecalhos()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Usuario-Id"] = "404";
        context.Request.Headers["X-Perfil"] = "Tech Lead";
        Assert.Null(new IdentidadeRequisicao(new HttpContextAccessor { HttpContext = context }).UsuarioId);
    }
}
