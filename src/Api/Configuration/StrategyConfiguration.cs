// <copyright file="StrategyConfiguration.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Configuration.Base;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Sdk.Strategies;
using Defra.Livestock.Sdk.Strategies.Operations;
using Defra.Livestock.Sdk.Strategies.Operations.Http.Rest.Client;
using Defra.Livestock.Sdk.Strategies.Operations.Resilience.CircuitBreaker.Policies;
using Microsoft.Extensions.Options;

public static class StrategyConfiguration
{
    public static IServiceCollection ConfigureStrategies(this IServiceCollection services)
    {
        // Strategies SDK REST client, registered before the factories so it carries header propagation
        // (x-cdp-request-id) to the cattle API.
        services.AddHttpClient<IRestHttpClient, RestHttpClient>().AddHeaderPropagation();

        services.AddStrategyFramework();

        services
            .AddRestStrategyFactory<CattleLookupService, CattleApiOptions>((factory, context, options) =>
                ConfigureRestStrategyFactoryForCattleApi(factory, context, options.Value))
            .AddRestStrategyFactory<HoldingLookupService, CattleApiOptions>((factory, context, options) =>
                ConfigureRestStrategyFactoryForCattleApi(factory, context, options.Value))
            .AddRestStrategyFactory<UserLookupService, CattleApiOptions>((factory, context, options) =>
                ConfigureRestStrategyFactoryForCattleApi(factory, context, options.Value))
            .AddRestStrategyFactory<EarTagLookupService, CattleApiOptions>((factory, context, options) =>
                ConfigureRestStrategyFactoryForCattleApi(factory, context, options.Value));

        services
            .AddCircuitBreakerStrategyFactory<CattleLookupService, CattleLookupOptions>(
                ConfigureCircuitBreakerStrategyFactoryForCattleApi)
            .AddCircuitBreakerStrategyFactory<HoldingLookupService, HoldingLookupOptions>(
                ConfigureCircuitBreakerStrategyFactoryForCattleApi)
            .AddCircuitBreakerStrategyFactory<UserLookupService, HoldingLookupOptions>(
                ConfigureCircuitBreakerStrategyFactoryForCattleApi)
            .AddCircuitBreakerStrategyFactory<EarTagLookupService, EarTagLookupOptions>(
                ConfigureCircuitBreakerStrategyFactoryForCattleApi);

        return services;
    }

    private static void ConfigureRestStrategyFactoryForCattleApi<T>(
        IRestStrategyFactory<T> factory,
        StrategyFactoryRegistrationContext<T> context,
        CattleApiOptions options)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            throw new InvalidOperationException(
                $"{CattleApiOptions.SectionName}:BaseUrl must be configured to call the cattle API.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                $"{CattleApiOptions.SectionName}:ApiKey must be configured to call the cattle API.");
        }

        factory
            .WithDefaultLogger(context.Logger)
            .WithDefaultApiDescription("Cattle API")
            .WithDefaultBaseUrl(options.BaseUrl)
            .WithDefaultJsonSerializerOptions(new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .WithDefaultApiKey(options.ApiKey);
    }

    private static void ConfigureCircuitBreakerStrategyFactoryForCattleApi<T>(
        ICircuitBreakerStrategyFactory<T> factory,
        StrategyFactoryRegistrationContext<T> context,
        ICircuitBreakerPolicyFactory policyFactory,
        IOptions<LookupOptions> options)
        where T : class
    {
        factory
            .WithDefaultLogger(context.Logger)
            .WithDefaultPolicy(policyFactory.CreateHttpPolicy())
            .WithDefaultOptions(options.Value.CircuitBreakers);
    }
}
