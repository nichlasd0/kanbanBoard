using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace KanbanBackend.Infrastructure
{
    public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
    {
        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken token)
        {
            document.Components ??= new OpenApiComponents();
            document.Components?.SecuritySchemes?["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            };
            return Task.CompletedTask;
        }
    }
}
