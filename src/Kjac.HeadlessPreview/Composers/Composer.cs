using System.Text.Json.Serialization.Metadata;
using Kjac.HeadlessPreview.Models.Configuration;
using Kjac.HeadlessPreview.Services;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Api.Common.OpenApi;
using Umbraco.Cms.Api.Management.OpenApi;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Extensions;

namespace Kjac.HeadlessPreview.Composers
{
    public sealed class Composer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.AddUnique<IDocumentPreviewService, NoopDocumentPreviewService>();
            builder.Services.AddUnique<IDocumentTypePreviewService, ConfigurableDocumentTypePreviewService>();
            builder.Services.Configure<HeadlessPreviewConfiguration>(
                builder.Config.GetSection(nameof(HeadlessPreview))
            );

            // Umbraco 18+ generates OpenAPI documents with Microsoft.AspNetCore.OpenApi instead of Swashbuckle.
            // The document builder applies Umbraco's operation IDs, tagging and [MapToApi] filtering; the backoffice
            // authentication replaces the former BackOfficeSecurityRequirementsOperationFilterBase.
            builder.AddBackOfficeOpenApiDocument(
                Constants.ApiName,
                document => document
                    .WithTitle("Headless Preview API")
                    .WithBackOfficeAuthentication()
                    .ConfigureOpenApiOptions(ConfigureOpenApiOptions));
        }

        private static void ConfigureOpenApiOptions(OpenApiOptions options)
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Version = "1.0";
                return Task.CompletedTask;
            });

            // Umbraco only applies its schema naming (e.g. the "Model" postfix) to its own types; this keeps the
            // schema names of the package's own models as they were with the former SchemaIdHandler.
            options.CreateSchemaReferenceId = CreateSchemaReferenceId;
        }

        private static string? CreateSchemaReferenceId(JsonTypeInfo jsonTypeInfo)
        {
            var defaultSchemaReferenceId = OpenApiOptions.CreateDefaultSchemaReferenceId(jsonTypeInfo);
            if (defaultSchemaReferenceId is null)
            {
                return null;
            }

            Type targetType = Nullable.GetUnderlyingType(jsonTypeInfo.Type) ?? jsonTypeInfo.Type;
            return targetType.Namespace?.StartsWith("Kjac.HeadlessPreview") is true
                   || targetType.Namespace?.StartsWith("Umbraco.Cms") is true
                ? UmbracoSchemaIdGenerator.Generate(targetType)
                : defaultSchemaReferenceId;
        }
    }
}
