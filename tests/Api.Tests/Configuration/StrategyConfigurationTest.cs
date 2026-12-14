// <copyright file="StrategyConfigurationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Configuration.Base;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Sdk.Strategies.Operations;
using Defra.Livestock.Sdk.Strategies.Operations.Http.Rest.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class StrategyConfigurationTest
{
    [Fact]
    public void ConfigureStrategiesShouldRegisterFactoriesForEachLookupService()
    {
        // Arrange
        using var provider = CreateProvider("http://cattle-api.test/", "test-key");
        using var scope = provider.CreateScope();

        // Act & Assert
        AssertFactoriesResolve<CattleLookupService>(scope.ServiceProvider);
        AssertFactoriesResolve<HoldingLookupService>(scope.ServiceProvider);
        AssertFactoriesResolve<UserLookupService>(scope.ServiceProvider);
        AssertFactoriesResolve<EarTagLookupService>(scope.ServiceProvider);
    }

    [Fact]
    public void ConfigureStrategiesShouldRegisterRestHttpClient()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["TraceHeader"] = "x-test-correlation-id", })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();
        services.ConfigureHeaderPropagation(configuration);
        services.ConfigureStrategies();

        using var provider = services.BuildServiceProvider();

        // Act & Assert
        provider.GetRequiredService<IRestHttpClient>().ShouldBeOfType<RestHttpClient>();
    }

    [Fact]
    public void ConfigureStrategiesShouldBindIndependentCircuitBreakerOptionsForEachLookupGroup()
    {
        // Arrange
        using var provider = CreateProvider("http://cattle-api.test/", "test-key");

        // Act & Assert
        AssertCircuitBreakers<CattleLookupOptions>(provider, 6, 0.6, 31000, 32000, 11);
        AssertCircuitBreakers<HoldingLookupOptions>(provider, 7, 0.7, 33000, 34000, 12);
        AssertCircuitBreakers<EarTagLookupOptions>(provider, 8, 0.8, 35000, 36000, 13);
    }

    [Theory]
    [InlineData(null, "test-key", "CattleApi:BaseUrl")]
    [InlineData(" ", "test-key", "CattleApi:BaseUrl")]
    [InlineData("http://cattle-api.test/", null, "CattleApi:ApiKey")]
    [InlineData("http://cattle-api.test/", " ", "CattleApi:ApiKey")]
    public void RestFactoriesShouldRequireCattleApiSettings(string? baseUrl, string? apiKey, string setting)
    {
        // Arrange
        using var provider = CreateProvider(baseUrl, apiKey);
        using var scope = provider.CreateScope();

        // Act & Assert
        AssertMissingSetting<CattleLookupService>(scope.ServiceProvider, setting);
        AssertMissingSetting<HoldingLookupService>(scope.ServiceProvider, setting);
        AssertMissingSetting<UserLookupService>(scope.ServiceProvider, setting);
    }

    private static ServiceProvider CreateProvider(string? baseUrl, string? apiKey)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CattleApi:BaseUrl"] = baseUrl,
                ["CattleApi:ApiKey"] = apiKey,
                ["CattleLookups:CircuitBreakers:ConsecutiveFailureThreshold"] = "6",
                ["CattleLookups:CircuitBreakers:FailureRatio"] = "0.6",
                ["CattleLookups:CircuitBreakers:SamplingDurationMs"] = "31000",
                ["CattleLookups:CircuitBreakers:DurationOfBreakMs"] = "32000",
                ["CattleLookups:CircuitBreakers:MinimumThroughput"] = "11",
                ["HoldingLookups:CircuitBreakers:ConsecutiveFailureThreshold"] = "7",
                ["HoldingLookups:CircuitBreakers:FailureRatio"] = "0.7",
                ["HoldingLookups:CircuitBreakers:SamplingDurationMs"] = "33000",
                ["HoldingLookups:CircuitBreakers:DurationOfBreakMs"] = "34000",
                ["HoldingLookups:CircuitBreakers:MinimumThroughput"] = "12",
                ["EarTagLookups:CircuitBreakers:ConsecutiveFailureThreshold"] = "8",
                ["EarTagLookups:CircuitBreakers:FailureRatio"] = "0.8",
                ["EarTagLookups:CircuitBreakers:SamplingDurationMs"] = "35000",
                ["EarTagLookups:CircuitBreakers:DurationOfBreakMs"] = "36000",
                ["EarTagLookups:CircuitBreakers:MinimumThroughput"] = "13",
            })
            .Build();

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddHttpClient();
        services.AddOptions<CattleApiOptions>().Bind(configuration.GetRequiredSection(CattleApiOptions.SectionName));

        services.AddOptions<CattleLookupOptions>()
            .Bind(configuration.GetRequiredSection(CattleLookupOptions.SectionName));

        services.AddOptions<HoldingLookupOptions>()
            .Bind(configuration.GetRequiredSection(HoldingLookupOptions.SectionName));

        services.AddOptions<EarTagLookupOptions>()
            .Bind(configuration.GetRequiredSection(EarTagLookupOptions.SectionName));

        services.AddSingleton<IConfiguration>(configuration);

        services.ConfigureStrategies();

        return services.BuildServiceProvider();
    }

    private static void AssertCircuitBreakers<TOptions>(
        IServiceProvider provider,
        int consecutiveFailureThreshold,
        double failureRatio,
        int samplingDuration,
        int durationOfBreak,
        int minimumThroughput)
        where TOptions : LookupOptions
    {
        var circuitBreakers = provider.GetRequiredService<IOptions<TOptions>>().Value.CircuitBreakers;
        circuitBreakers.ConsecutiveFailureThreshold.ShouldBe(consecutiveFailureThreshold);
        circuitBreakers.FailureRatio.ShouldBe(failureRatio);
        circuitBreakers.SamplingDurationMs.ShouldBe(samplingDuration);
        circuitBreakers.DurationOfBreakMs.ShouldBe(durationOfBreak);
        circuitBreakers.MinimumThroughput.ShouldBe(minimumThroughput);
    }

    private static void AssertFactoriesResolve<T>(IServiceProvider provider)
        where T : class
    {
        provider.GetRequiredService<IRestStrategyFactory<T>>().ShouldNotBeNull();
        provider.GetRequiredService<ICircuitBreakerStrategyFactory<T>>().ShouldNotBeNull();
    }

    private static void AssertMissingSetting<T>(IServiceProvider provider, string setting)
        where T : class
    {
        Should.Throw<InvalidOperationException>(provider.GetRequiredService<IRestStrategyFactory<T>>)
            .Message.ShouldContain(setting);
    }
}
