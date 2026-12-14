// <copyright file="CattleLookupOptionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration.Options;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Microsoft.Extensions.Configuration;

public sealed class CattleLookupOptionsTest
{
    [Fact]
    public void CattleLookupOptionsShouldBindCircuitBreakerSettingsFromItsSection()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{CattleLookupOptions.SectionName}:CircuitBreakers:ConsecutiveFailureThreshold"] = "6",
                [$"{CattleLookupOptions.SectionName}:CircuitBreakers:FailureRatio"] = "0.6",
                [$"{CattleLookupOptions.SectionName}:CircuitBreakers:SamplingDurationMs"] = "31000",
                [$"{CattleLookupOptions.SectionName}:CircuitBreakers:MinimumThroughput"] = "11",
                [$"{CattleLookupOptions.SectionName}:CircuitBreakers:DurationOfBreakMs"] = "32000",
            })
            .Build();

        var options = new CattleLookupOptions();

        // Act
        configuration.GetRequiredSection(CattleLookupOptions.SectionName).Bind(options);

        // Assert
        options.CircuitBreakers.ConsecutiveFailureThreshold.ShouldBe(6);
        options.CircuitBreakers.FailureRatio.ShouldBe(0.6);
        options.CircuitBreakers.SamplingDurationMs.ShouldBe(31000);
        options.CircuitBreakers.MinimumThroughput.ShouldBe(11);
        options.CircuitBreakers.DurationOfBreakMs.ShouldBe(32000);
    }
}
