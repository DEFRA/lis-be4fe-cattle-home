// <copyright file="DomainServicesConfiguration.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration;

using Defra.Livestock.Be4Fe.Api.Services;

public static class DomainServicesConfiguration
{
    public static IServiceCollection ConfigureDomainServices(this IServiceCollection services)
    {
        services.AddScoped<ICattleLookupService, CattleLookupService>();
        services.AddScoped<IEarTagLookupService, EarTagLookupService>();
        services.AddScoped<IHoldingLookupService, HoldingLookupService>();
        services.AddScoped<IUserLookupService, UserLookupService>();

        return services;
    }
}
