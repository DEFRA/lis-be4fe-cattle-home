// <copyright file="StrategyConfigurationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Sdk.Strategies.Operations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public sealed class StrategyConfigurationTest
{
    [Fact]
    public void AddStrategiesShouldRegisterFactoriesForEachLookupService()
    {
        // Arrange
        using var provider = CreateProvider("http://cattle-api.test/", "test-key");
        using var scope = provider.CreateScope();

        // Act & Assert
        AssertFactoriesResolve<CattleLookupService>(scope.ServiceProvider);
        AssertFactoriesResolve<HoldingLookupService>(scope.ServiceProvider);
        AssertFactoriesResolve<UserLookupService>(scope.ServiceProvider);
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
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpClient();
        services.AddOptions<CattleApiOptions>().BindConfiguration(CattleApiOptions.SectionName);
        services.AddSingleton<IConfiguration>(
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["CattleApi:BaseUrl"] = baseUrl, ["CattleApi:ApiKey"] = apiKey,
                })
                .Build());
        services.AddStrategies();
        return services.BuildServiceProvider();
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
