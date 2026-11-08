using System.Security.Claims;
using JustDoTheWork.DTO;
using JustDoTheWork.Infrastructure.Seguranca;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Aplicacao = JustDoTheWork.Controller.AutenticacaoController;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Route("api/v1/autenticacao")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AutenticacaoController(Aplicacao autenticacao, IUsuarioAtual usuarioAtual) : ControllerBase
{
    [AllowAnonymous, HttpPost("entrar"), EnableRateLimiting("login")]
    public async Task<ActionResult<UsuarioSessaoDTO>> Entrar(EntrarDTO dados, CancellationToken ct)
    {
        var usuario = await autenticacao.EntrarAsync(dados, ct);
        var identidade = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidade),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = false });
        return Ok(usuario);
    }

    [Authorize, HttpGet("sessao")]
    public async Task<ActionResult<UsuarioSessaoDTO>> Sessao(CancellationToken ct) => Ok(await usuarioAtual.ObterAsync(ct));

    [Authorize, HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}
