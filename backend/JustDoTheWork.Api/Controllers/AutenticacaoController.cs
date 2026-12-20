using System.Security.Claims;
using Aplicacao = JustDoTheWork.Application.Services.AutenticacaoService;
using JustDoTheWork.Application.Abstractions.Security;
using JustDoTheWork.Application.DTOs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JustDoTheWork.Api.Controllers;

[ApiController, Route("api/v1/autenticacao")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AutenticacaoController(Aplicacao autenticacao, IUsuarioAtual usuarioAtual) : ApiControllerBase
{
    [AllowAnonymous, HttpPost("entrar"), EnableRateLimiting("login")]
    public Task<ActionResult<UsuarioSessaoDTO>> Entrar(EntrarDTO dados, CancellationToken ct)
        => ExecutarAsync<UsuarioSessaoDTO>(async () =>
        {
            var usuario = await autenticacao.EntrarAsync(dados, ct);
            var identidade = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidade),
                new AuthenticationProperties { IsPersistent = false, AllowRefresh = false });
            return Ok(usuario);
        });

    [Authorize, HttpGet("sessao")]
    public Task<ActionResult<UsuarioSessaoDTO>> Sessao(CancellationToken ct)
        => ExecutarAsync<UsuarioSessaoDTO>(async () => Ok(await usuarioAtual.ObterAsync(ct)));

    [Authorize, HttpPost("sair")]
    public Task<IActionResult> Sair()
        => ExecutarAsync(async () =>
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return NoContent();
        });
}
