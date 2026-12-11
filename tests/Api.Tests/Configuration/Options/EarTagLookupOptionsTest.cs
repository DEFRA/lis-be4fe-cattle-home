// <copyright file="EarTagLookupOptionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration.Options;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Microsoft.Extensions.Configuration;

public sealed class EarTagLookupOptionsTest
{
    [Fact]
    public void EarTagLookupOptionsShouldBindCircuitBreakerSettingsFromItsSection()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{EarTagLookupOptions.SectionName}:CircuitBreakers:ConsecutiveFailureThreshold"] = "8",
                [$"{EarTagLookupOptions.SectionName}:CircuitBreakers:FailureRatio"] = "0.8",
                [$"{EarTagLookupOptions.SectionName}:CircuitBreakers:SamplingDurationMs"] = "35000",
                [$"{EarTagLookupOptions.SectionName}:CircuitBreakers:MinimumThroughput"] = "13",
                [$"{EarTagLookupOptions.SectionName}:CircuitBreakers:DurationOfBreakMs"] = "36000",
            })
            .Build();

        var options = new EarTagLookupOptions();

        // Act
        configuration.GetRequiredSection(EarTagLookupOptions.SectionName).Bind(options);

        // Assert
        options.CircuitBreakers.ConsecutiveFailureThreshold.ShouldBe(8);
        options.CircuitBreakers.FailureRatio.ShouldBe(0.8);
        options.CircuitBreakers.SamplingDurationMs.ShouldBe(35000);
        options.CircuitBreakers.MinimumThroughput.ShouldBe(13);
        options.CircuitBreakers.DurationOfBreakMs.ShouldBe(36000);
    }
}
