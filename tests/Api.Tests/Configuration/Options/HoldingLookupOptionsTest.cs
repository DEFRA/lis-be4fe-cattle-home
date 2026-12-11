// <copyright file="HoldingLookupOptionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration.Options;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Microsoft.Extensions.Configuration;

public sealed class HoldingLookupOptionsTest
{
    [Fact]
    public void HoldingLookupOptionsShouldBindCircuitBreakerSettingsFromItsSection()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{HoldingLookupOptions.SectionName}:CircuitBreakers:ConsecutiveFailureThreshold"] = "7",
                [$"{HoldingLookupOptions.SectionName}:CircuitBreakers:FailureRatio"] = "0.7",
                [$"{HoldingLookupOptions.SectionName}:CircuitBreakers:SamplingDurationMs"] = "33000",
                [$"{HoldingLookupOptions.SectionName}:CircuitBreakers:MinimumThroughput"] = "12",
                [$"{HoldingLookupOptions.SectionName}:CircuitBreakers:DurationOfBreakMs"] = "34000",
            })
            .Build();

        var options = new HoldingLookupOptions();

        // Act
        configuration.GetRequiredSection(HoldingLookupOptions.SectionName).Bind(options);

        // Assert
        options.CircuitBreakers.ConsecutiveFailureThreshold.ShouldBe(7);
        options.CircuitBreakers.FailureRatio.ShouldBe(0.7);
        options.CircuitBreakers.SamplingDurationMs.ShouldBe(33000);
        options.CircuitBreakers.MinimumThroughput.ShouldBe(12);
        options.CircuitBreakers.DurationOfBreakMs.ShouldBe(34000);
    }
}
