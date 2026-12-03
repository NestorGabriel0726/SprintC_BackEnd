using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SistemaBancario.Api.DTOs;
using SistemaBancario.Api.Services;

namespace SistemaBancario.Api.Controllers;

[ApiController]
[Authorize(Policy = "ClienteAutenticado")]
[Route("api/contas")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ContasController(BancoService banco) : ControllerBase
{
    private string Titular => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ContaResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ContaResponse>>> Listar() => Ok(await banco.Listar(Titular));

    [HttpGet("{numero}")]
    [ProducesResponseType<ContaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContaResponse>> Buscar(string numero) => Ok(await banco.Buscar(Titular, numero));

    [HttpPost]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ContaResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ContaResponse>> Criar(NovaContaRequest request)
    {
        var conta = await banco.Criar(Titular, request);
        return CreatedAtAction(nameof(Buscar), new { numero = conta.NumeroConta }, conta);
    }

    [HttpPut("{numero}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(string numero, NovaContaRequest request)
    {
        await banco.Atualizar(Titular, numero, request);
        return NoContent();
    }

    [HttpDelete("{numero}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Excluir(string numero)
    {
        await banco.Excluir(Titular, numero);
        return NoContent();
    }

    [HttpPost("{numero}/depositos")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<DepositoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DepositoResponse>> Depositar(string numero, MovimentacaoRequest request) =>
        Ok(await banco.Depositar(Titular, numero, request));

    [HttpPost("{numero}/saques")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<SaqueResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaqueResponse>> Sacar(string numero, MovimentacaoRequest request) =>
        Ok(await banco.Sacar(Titular, numero, request));

    [HttpPost("{numero}/rendimento")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<RendimentoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RendimentoResponse>> AplicarRendimento(string numero) =>
        Ok(await banco.AplicarRendimento(Titular, numero));

    [HttpPost("{numero}/emprestimos")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<EmprestimoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EmprestimoResponse>> RealizarEmprestimo(string numero, MovimentacaoRequest request) =>
        Ok(await banco.RealizarEmprestimo(Titular, numero, request));

    [HttpGet("{numero}/transacoes")]
    [ProducesResponseType<IReadOnlyList<TransacaoResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<TransacaoResponse>>> Historico(string numero) => Ok(await banco.Historico(Titular, numero));
}
