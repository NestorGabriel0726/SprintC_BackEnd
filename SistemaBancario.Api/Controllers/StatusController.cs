using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SistemaBancario.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api")]
public sealed class StatusController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "ok" });

    [HttpGet("boas-vindas")]
    public IActionResult BoasVindas() => Ok(new { mensagem = "Bem-vindo ao sistema!" });
}
