// <copyright file="CattleApiOptionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Microsoft.Extensions.Configuration;

public sealed class CattleApiOptionsTest
{
    [Fact]
    public void CattleApiOptionsShouldHaveDefaultValues()
    {
        // Arrange & Act
        var options = new CattleApiOptions();

        // Assert
        CattleApiOptions.SectionName.ShouldBe("CattleApi");
        options.BaseUrl.ShouldBeNull();
        options.ApiKey.ShouldBeNull();
        options.GetHoldingDetailsTimeout.ShouldBe(60000);
        options.SearchHoldingsTimeout.ShouldBe(60000);
        options.SearchCattleTimeout.ShouldBe(60000);
        options.GetCattleDetailsTimeout.ShouldBe(60000);
        options.GetUserDetailsTimeout.ShouldBe(60000);
        options.CreateUserTimeout.ShouldBe(60000);

        foreach (var circuitBreaker in new[] { options.Holdings, options.Animals })
        {
            circuitBreaker.CircuitBreakerConsecutiveFailureThreshold.ShouldBeNull();
            circuitBreaker.CircuitBreakerFailureRatio.ShouldBeNull();
            circuitBreaker.CircuitBreakerSamplingDuration.ShouldBeNull();
            circuitBreaker.CircuitBreakerDurationOfBreak.ShouldBe(30000);
            circuitBreaker.CircuitBreakerMinimumThroughput.ShouldBeNull();
        }
    }

    [Fact]
    public void CattleApiOptionsShouldAllowSettingAllProperties()
    {
        // Arrange & Act
        var options = new CattleApiOptions
        {
            BaseUrl = "https://cattle-api.service.gov.uk",
            ApiKey = "test123",
            GetHoldingDetailsTimeout = 1000,
            SearchHoldingsTimeout = 2000,
            SearchCattleTimeout = 3000,
            GetCattleDetailsTimeout = 4000,
            GetUserDetailsTimeout = 5000,
            CreateUserTimeout = 6000,
        };

        // Assert
        options.BaseUrl.ShouldBe("https://cattle-api.service.gov.uk");
        options.ApiKey.ShouldBe("test123");
        options.GetHoldingDetailsTimeout.ShouldBe(1000);
        options.SearchHoldingsTimeout.ShouldBe(2000);
        options.SearchCattleTimeout.ShouldBe(3000);
        options.GetCattleDetailsTimeout.ShouldBe(4000);
        options.GetUserDetailsTimeout.ShouldBe(5000);
        options.CreateUserTimeout.ShouldBe(6000);
    }

    [Fact]
    public void CattleApiOptionsShouldBindFromConfigurationSection()
    {
        // Arrange
        var inMemorySettings = new Dictionary<string, string?>
        {
            ["CattleApi:BaseUrl"] = "https://cattle-api.service.gov.uk",
            ["CattleApi:ApiKey"] = "config-api-key",
            ["CattleApi:GetHoldingDetailsTimeout"] = "15000",
            ["CattleApi:SearchHoldingsTimeout"] = "25000",
            ["CattleApi:SearchCattleTimeout"] = "35000",
            ["CattleApi:GetCattleDetailsTimeout"] = "45000",
            ["CattleApi:GetUserDetailsTimeout"] = "55000",
            ["CattleApi:CreateUserTimeout"] = "65000",
            ["CattleApi:Holdings:CircuitBreakerConsecutiveFailureThreshold"] = "6",
            ["CattleApi:Holdings:CircuitBreakerFailureRatio"] = "0.6",
            ["CattleApi:Holdings:CircuitBreakerSamplingDuration"] = "31000",
            ["CattleApi:Holdings:CircuitBreakerDurationOfBreak"] = "32000",
            ["CattleApi:Holdings:CircuitBreakerMinimumThroughput"] = "11",
            ["CattleApi:Animals:CircuitBreakerConsecutiveFailureThreshold"] = "7",
            ["CattleApi:Animals:CircuitBreakerFailureRatio"] = "0.7",
            ["CattleApi:Animals:CircuitBreakerSamplingDuration"] = "33000",
            ["CattleApi:Animals:CircuitBreakerDurationOfBreak"] = "34000",
            ["CattleApi:Animals:CircuitBreakerMinimumThroughput"] = "12",
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        var options = new CattleApiOptions();

        // Act
        configuration.GetRequiredSection(CattleApiOptions.SectionName).Bind(options);

        // Assert
        options.BaseUrl.ShouldBe("https://cattle-api.service.gov.uk");
        options.ApiKey.ShouldBe("config-api-key");
        options.GetHoldingDetailsTimeout.ShouldBe(15000);
        options.SearchHoldingsTimeout.ShouldBe(25000);
        options.SearchCattleTimeout.ShouldBe(35000);
        options.GetCattleDetailsTimeout.ShouldBe(45000);
        options.GetUserDetailsTimeout.ShouldBe(55000);
        options.CreateUserTimeout.ShouldBe(65000);
        options.Holdings.CircuitBreakerConsecutiveFailureThreshold.ShouldBe(6);
        options.Holdings.CircuitBreakerFailureRatio.ShouldBe(0.6);
        options.Holdings.CircuitBreakerSamplingDuration.ShouldBe(31000);
        options.Holdings.CircuitBreakerDurationOfBreak.ShouldBe(32000);
        options.Holdings.CircuitBreakerMinimumThroughput.ShouldBe(11);
        options.Animals.CircuitBreakerConsecutiveFailureThreshold.ShouldBe(7);
        options.Animals.CircuitBreakerFailureRatio.ShouldBe(0.7);
        options.Animals.CircuitBreakerSamplingDuration.ShouldBe(33000);
        options.Animals.CircuitBreakerDurationOfBreak.ShouldBe(34000);
        options.Animals.CircuitBreakerMinimumThroughput.ShouldBe(12);
    }
}
