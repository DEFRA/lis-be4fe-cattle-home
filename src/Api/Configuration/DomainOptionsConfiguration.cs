// <copyright file="DomainOptionsConfiguration.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Microsoft.Extensions.Options;

public static class DomainOptionsConfiguration
{
    public static IServiceCollection ConfigureDomainOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<CattleApiOptions>()
            .Bind(configuration.GetRequiredSection(CattleApiOptions.SectionName));

        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CattleApiOptions>>().Value);

        services.AddOptions<CattleLookupOptions>()
            .Bind(configuration.GetRequiredSection(CattleLookupOptions.SectionName));

        services.AddOptions<EarTagLookupOptions>()
            .Bind(configuration.GetRequiredSection(EarTagLookupOptions.SectionName));

        services.AddOptions<HoldingLookupOptions>()
            .Bind(configuration.GetRequiredSection(HoldingLookupOptions.SectionName));

        return services;
    }
}
