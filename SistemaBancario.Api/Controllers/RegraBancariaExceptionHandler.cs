using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SistemaBancario.Api.Services;

namespace SistemaBancario.Api.Controllers;

public sealed class RegraBancariaExceptionHandler(IProblemDetailsService details) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RegraBancariaException regra)
            return false;

        context.Response.StatusCode = regra.Status;
        return await details.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = regra.Status,
                Detail = regra.Message,
                Extensions = { ["mensagem"] = regra.Message }
            }
        });
    }
}
