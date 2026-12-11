// <copyright file="CachingOptionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration.Options;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class CachingOptionsTest
{
    [Fact]
    public void CachingOptionsShouldHaveDefaultValues()
    {
        // Arrange & Act
        var options = new CachingOptions();

        // Assert
        CachingOptions.SectionName.ShouldBe("Cache");

        options.DurationMinutes.ShouldBe(5);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1440)]
    public void CachingOptionsShouldBindAndValidateInclusiveDurationBounds(int durationMinutes)
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cache:DurationMinutes"] = durationMinutes.ToString(),
            })
            .Build();

        // Act
        var options = CreateValidatedOptions(configuration);

        // Assert
        options.DurationMinutes.ShouldBe(durationMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    public void CachingOptionsShouldRejectDurationOutsideSupportedRange(int durationMinutes)
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cache:DurationMinutes"] = durationMinutes.ToString(),
            })
            .Build();

        // Act & Assert
        Should.Throw<OptionsValidationException>(() => CreateValidatedOptions(configuration));
    }

    private static CachingOptions CreateValidatedOptions(IConfiguration configuration)
    {
        var services = new ServiceCollection();

        services.AddOptions<CachingOptions>()
            .Bind(configuration.GetRequiredSection(CachingOptions.SectionName))
            .ValidateDataAnnotations();

        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<CachingOptions>>().Value;
    }
}
