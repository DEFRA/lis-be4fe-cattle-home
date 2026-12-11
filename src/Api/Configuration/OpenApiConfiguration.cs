// <copyright file="OpenApiConfiguration.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration;

using System.Diagnostics.CodeAnalysis;
using Defra.Livestock.Be4Fe.Api.Middleware;
using Microsoft.OpenApi;

public static class OpenApiConfiguration
{
    [ExcludeFromCodeCoverage]
    public static IServiceCollection ConfigureOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Cattle Home API",
                    Version = "v1",
                    Description =
                        "BE4FE API surface for the cattle-home Node application, including cached CPH, cattle list, and cattle detail lookups.",
                };

                return Task.CompletedTask;
            });

            options.AddApiKeySecurity();
            options.AddCorrelationIdHeader();
        });

        return services;
    }
}
