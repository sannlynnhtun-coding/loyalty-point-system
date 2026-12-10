using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LoyaltySystem.Api.Infrastructure;

public class SystemIdHeaderFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var needsAdmin = context.MethodInfo.GetCustomAttributes(typeof(RequirePermissionAttribute), true).Length > 0
            || context.MethodInfo.DeclaringType?.GetCustomAttributes(typeof(RequirePermissionAttribute), true).Length > 0
            || context.MethodInfo.Name is "Me" or "Logout";
        if (needsAdmin)
        {
            operation.Security = [new OpenApiSecurityRequirement {
                [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
            }];
        }
        operation.Parameters ??= new List<OpenApiParameter>();

        // Check if the parameter is already defined in the method signature (e.g. via [FromHeader])
        var hasSystemIdHeader = operation.Parameters.Any(p => 
            p.Name.Equals("x-system-id", StringComparison.OrdinalIgnoreCase) && 
            p.In == ParameterLocation.Header);

        if (!hasSystemIdHeader)
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "x-system-id",
                In = ParameterLocation.Header,
                Required = false, // Or set to true if it should be globally required in the UI
                Schema = new OpenApiSchema
                {
                    Type = "string"
                },
                Description = "System Identifier for multi-tenant endpoints"
            });
        }

        var hasApiKeyHeader = operation.Parameters.Any(p =>
            p.Name.Equals("x-api-key", StringComparison.OrdinalIgnoreCase) &&
            p.In == ParameterLocation.Header);

        if (!hasApiKeyHeader)
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "x-api-key",
                In = ParameterLocation.Header,
                Required = false,
                Schema = new OpenApiSchema { Type = "string", Format = "uuid" },
                Description = "Required with x-system-id for public integration endpoints."
            });
        }
    }
}
