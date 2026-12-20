using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using JustDoTheWork.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace JustDoTheWork.Tests;

public sealed class ApiGravacaoIsoladaTests
{
    [Fact]
    public async Task ApiValidaAntiforgeryEGravaSomenteNoBancoIsoladoDoTeste()
    {
        await using var banco = await BancoTeste.CriarAsync();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Development").ConfigureServices(services =>
            {
                services.AddSingleton<IDbContextFactory<JustDoTheWorkDbContext>>(banco);
                services.AddDataProtection().UseEphemeralDataProtectionProvider();
                services.AddAuthentication("Teste").AddScheme<AuthenticationSchemeOptions, AutenticacaoSomenteTeste>("Teste", _ => { });
            }));
        using var client = factory.CreateClient(new() { HandleCookies = true });
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/projetos", new { nome = "Sem token" })).StatusCode);
        using var token = JsonDocument.Parse(await client.GetStringAsync("/api/v1/antiforgery"));
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token.RootElement.GetProperty("token").GetString());
        var criado = await client.PostAsJsonAsync("/api/v1/projetos", new { nome = "Projeto via HTTP" });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        Assert.NotNull(criado.Headers.Location);
        using var projeto = JsonDocument.Parse(await client.GetStringAsync(criado.Headers.Location));
        Assert.Equal("Projeto via HTTP", projeto.RootElement.GetProperty("nome").GetString());
        var id = projeto.RootElement.GetProperty("id").GetInt32();
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/v1/projetos/{id}", new { nome = "Editado via HTTP" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/projetos/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/projetos/{id}")).StatusCode);
    }
}

public sealed class AutenticacaoSomenteTeste(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "404")], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}
