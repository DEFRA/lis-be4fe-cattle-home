// <copyright file="DomainOptionsConfigurationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class DomainOptionsConfigurationTest
{
    [Fact]
    public void ConfigureDomainOptionsShouldBindItsOptionsAndRegisterCattleApiSingleton()
    {
        // Arrange
        var configuration = CreateConfiguration();
        var services = new ServiceCollection();

        // Act
        services.ConfigureDomainOptions(configuration);
        using var provider = services.BuildServiceProvider();

        // Assert
        var cattleApiOptions = provider.GetRequiredService<IOptions<CattleApiOptions>>().Value;

        cattleApiOptions.BaseUrl.ShouldBe("https://cattle-api.test");
        cattleApiOptions.GetEarTagTimeout.ShouldBe(8000);

        provider.GetRequiredService<CattleApiOptions>().ShouldBeSameAs(cattleApiOptions);
        provider.GetRequiredService<IOptions<CattleLookupOptions>>().Value.CircuitBreakers.ConsecutiveFailureThreshold
            .ShouldBe(6);
        provider.GetRequiredService<IOptions<EarTagLookupOptions>>().Value.CircuitBreakers.ConsecutiveFailureThreshold
            .ShouldBe(7);
        provider.GetRequiredService<IOptions<HoldingLookupOptions>>().Value.CircuitBreakers.ConsecutiveFailureThreshold
            .ShouldBe(8);
    }

    [Theory]
    [InlineData(CattleApiOptions.SectionName)]
    [InlineData(CattleLookupOptions.SectionName)]
    [InlineData(EarTagLookupOptions.SectionName)]
    [InlineData(HoldingLookupOptions.SectionName)]
    public void ConfigureDomainOptionsShouldRequireEveryRegisteredOptionsSection(string missingSection)
    {
        // Arrange
        var configuration = CreateConfiguration(missingSection);
        var services = new ServiceCollection();

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => services.ConfigureDomainOptions(configuration));
    }

    private static IConfiguration CreateConfiguration(string? missingSection = null)
    {
        var settings = CreateSettings();

        if (missingSection is not null)
        {
            foreach (var key in settings.Keys
                         .Where(key => key.StartsWith($"{missingSection}:", StringComparison.Ordinal)).ToArray())
            {
                settings.Remove(key);
            }
        }

        return BuildConfiguration(settings);
    }

    private static Dictionary<string, string?> CreateSettings() => new()
    {
        [$"{CattleApiOptions.SectionName}:BaseUrl"] = "https://cattle-api.test",
        [$"{CattleApiOptions.SectionName}:ApiKey"] = "test-api-key",
        [$"{CattleApiOptions.SectionName}:GetEarTagTimeout"] = "8000",
        [$"{CattleLookupOptions.SectionName}:CircuitBreakers:ConsecutiveFailureThreshold"] = "6",
        [$"{EarTagLookupOptions.SectionName}:CircuitBreakers:ConsecutiveFailureThreshold"] = "7",
        [$"{HoldingLookupOptions.SectionName}:CircuitBreakers:ConsecutiveFailureThreshold"] = "8",
    };

    private static IConfiguration BuildConfiguration(Dictionary<string, string?> settings) => new ConfigurationBuilder()
        .AddInMemoryCollection(settings)
        .Build();
}
