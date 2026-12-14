// <copyright file="HeaderPropagationConfiguration.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration;

public static class HeaderPropagationConfiguration
{
    public static IServiceCollection ConfigureHeaderPropagation(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var traceHeader = configuration.GetValue<string>("TraceHeader");

        services.AddHeaderPropagation(options =>
        {
            if (!string.IsNullOrWhiteSpace(traceHeader))
            {
                options.Headers.Add(traceHeader);
            }
        });

        return services;
    }
}
