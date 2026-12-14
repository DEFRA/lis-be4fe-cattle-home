// <copyright file="DataCacheConfigurationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Repositories.Caching;
using Defra.Livestock.Be4Fe.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class DataCacheConfigurationTest
{
    [Fact]
    public void ConfigureDataCacheShouldRegisterSingletonsAndReturnServices()
    {
        // Arrange
        var configuration = CreateConfiguration(23);
        var services = new ServiceCollection();

        // Act
        var result = services.ConfigureDataCache(configuration);
        using var provider = services.BuildServiceProvider();

        // Assert
        result.ShouldBeSameAs(services);

        provider.GetRequiredService<IOptions<CachingOptions>>().Value.DurationMinutes.ShouldBe(23);

        var repository = services.Single(service => service.ServiceType == typeof(IExternalDataCacheRepository));

        repository.Lifetime.ShouldBe(ServiceLifetime.Singleton);
        repository.ImplementationType.ShouldBe(typeof(MongoExternalDataCacheRepository));

        var cacheService = services.Single(service => service.ServiceType == typeof(ICachedDataService));

        cacheService.Lifetime.ShouldBe(ServiceLifetime.Singleton);
        cacheService.ImplementationType.ShouldBe(typeof(CachedDataService));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1440)]
    public void ConfigureDataCacheShouldBindAndValidateInclusiveDurationBounds(int durationMinutes)
    {
        // Arrange
        var configuration = CreateConfiguration(durationMinutes);
        var services = new ServiceCollection();

        services.ConfigureDataCache(configuration);
        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<CachingOptions>>().Value;

        // Assert
        options.DurationMinutes.ShouldBe(durationMinutes);
    }

    [Fact]
    public void ConfigureDataCacheShouldRequireTheCacheSection()
    {
        // Arrange
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var services = new ServiceCollection();

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => services.ConfigureDataCache(configuration));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1441)]
    public async Task ConfigureDataCacheShouldValidateOptionsOnStartup(int durationMinutes)
    {
        // Arrange
        var configuration = CreateConfiguration(durationMinutes);
        var services = new ServiceCollection();

        services.ConfigureDataCache(configuration);

        await using var provider = services.BuildServiceProvider();
        var startupValidator = provider.GetRequiredService<IAsyncStartupValidator>();

        // Act & Assert
        await Should.ThrowAsync<OptionsValidationException>(() => startupValidator.ValidateAsync());
    }

    private static IConfiguration CreateConfiguration(int durationMinutes) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{CachingOptions.SectionName}:DurationMinutes"] = durationMinutes.ToString(),
        })
        .Build();
}
