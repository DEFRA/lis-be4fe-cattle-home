// <copyright file="StrategyConfiguration.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Sdk.Strategies;
using Defra.Livestock.Sdk.Strategies.Operations;
using Defra.Livestock.Sdk.Strategies.Operations.Resilience.CircuitBreaker.Policies;

public static class StrategyConfiguration
{
    public static IServiceCollection AddStrategies(this IServiceCollection services)
    {
        services.AddStrategyFramework();

        services
            .AddRestStrategyFactory<CattleLookupService, CattleApiOptions>((factory, context, options) =>
                ConfigureRestStrategyFactoryForCattleApi(factory, context, options.Value))
            .AddRestStrategyFactory<HoldingLookupService, CattleApiOptions>((factory, context, options) =>
                ConfigureRestStrategyFactoryForCattleApi(factory, context, options.Value))
            .AddRestStrategyFactory<UserLookupService, CattleApiOptions>((factory, context, options) =>
                ConfigureRestStrategyFactoryForCattleApi(factory, context, options.Value));

        services
            .AddCircuitBreakerStrategyFactory<CattleLookupService, CattleApiOptions>((
                    factory,
                    context,
                    policyFactory,
                    options) =>
                ConfigureCircuitBreakerStrategyFactoryForCattleApi(
                    factory,
                    context,
                    policyFactory,
                    options.Value.Animals))
            .AddCircuitBreakerStrategyFactory<HoldingLookupService, CattleApiOptions>((
                    factory,
                    context,
                    policyFactory,
                    options) =>
                ConfigureCircuitBreakerStrategyFactoryForCattleApi(
                    factory,
                    context,
                    policyFactory,
                    options.Value.Holdings))
            .AddCircuitBreakerStrategyFactory<UserLookupService, CattleApiOptions>((
                    factory,
                    context,
                    policyFactory,
                    options) =>
                ConfigureCircuitBreakerStrategyFactoryForCattleApi(
                    factory,
                    context,
                    policyFactory,
                    options.Value.Holdings));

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
        CircuitBreakerOptions options)
        where T : class
    {
        factory
            .WithDefaultLogger(context.Logger)
            .WithDefaultPolicy(policyFactory.CreateHttpPolicy())
            .WithDefaultDurationOfBreak(options.CircuitBreakerDurationOfBreak)
            .When(
                options.CircuitBreakerSamplingDuration is > 0,
                f => f.WithDefaultSamplingDuration(options.CircuitBreakerSamplingDuration!.Value))
            .When(
                options.CircuitBreakerMinimumThroughput is > 0,
                f => f.WithDefaultMinimumThroughput(options.CircuitBreakerMinimumThroughput!.Value))
            .When(
                options.CircuitBreakerConsecutiveFailureThreshold is > 0,
                sf => sf.WithDefaultConsecutiveFailureThreshold(
                    options.CircuitBreakerConsecutiveFailureThreshold!.Value))
            .When(
                options.CircuitBreakerFailureRatio is > 0,
                f => f.WithDefaultFailureRatio(
                    options.CircuitBreakerFailureRatio!.Value));
    }
}
