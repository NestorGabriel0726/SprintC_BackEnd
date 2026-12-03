using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SistemaBancario.Api.Controllers;

public sealed class SwaggerBearerFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument document, DocumentFilterContext context)
    {
        foreach (var description in context.ApiDescriptions)
        {
            var metadata = description.ActionDescriptor.EndpointMetadata;
            if (!metadata.OfType<IAuthorizeData>().Any() || metadata.OfType<IAllowAnonymous>().Any())
                continue;

            if (description.RelativePath is { } path && description.HttpMethod is { } method
                && document.Paths.TryGetValue("/" + path.Split('?')[0], out var item)
                && item.Operations?.TryGetValue(new HttpMethod(method), out var operation) == true)
            {
                operation.Security =
                [
                    new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }
                ];
            }
        }
    }
}
