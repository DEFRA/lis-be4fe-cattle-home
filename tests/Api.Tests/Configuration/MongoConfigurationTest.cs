// <copyright file="MongoConfigurationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Utils.Mongo;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class MongoConfigurationTest
{
    [Fact]
    public void ConfigureMongoShouldBindOptionsAndRegisterMongoDbClientFactoryAsSingleton()
    {
        // Arrange
        var configuration = CreateConfiguration("mongodb://mongo.test/db", "cattle-home");
        var services = new ServiceCollection();

        // Act
        var result = services.ConfigureMongo(configuration);
        using var provider = services.BuildServiceProvider();

        // Assert
        result.ShouldBeSameAs(services);

        var options = provider.GetRequiredService<IOptions<MongoOptions>>().Value;

        options.DatabaseUri.ShouldBe("mongodb://mongo.test/db");
        options.DatabaseName.ShouldBe("cattle-home");

        var descriptor = services.Single(service => service.ServiceType == typeof(IMongoDbClientFactory));

        descriptor.Lifetime.ShouldBe(ServiceLifetime.Singleton);
        descriptor.ImplementationType.ShouldBe(typeof(MongoDbClientFactory));
    }

    [Fact]
    public void ConfigureMongoShouldRequireTheMongoSection()
    {
        // Arrange
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var services = new ServiceCollection();

        // Act & Assert
        Should.Throw<InvalidOperationException>(() => services.ConfigureMongo(configuration));
    }

    [Theory]
    [InlineData("DatabaseUri", "")]
    [InlineData("DatabaseName", " ")]
    public async Task ConfigureMongoShouldValidateOptionsOnStartup(string settingName, string settingValue)
    {
        // Arrange
        var configuration = CreateConfiguration("mongodb://mongo.test/db", "cattle-home", settingName, settingValue);
        var services = new ServiceCollection();

        services.ConfigureMongo(configuration);

        await using var provider = services.BuildServiceProvider();
        var startupValidator = provider.GetRequiredService<IAsyncStartupValidator>();

        // Act & Assert
        await Should.ThrowAsync<OptionsValidationException>(() => startupValidator.ValidateAsync());
    }

    private static IConfiguration CreateConfiguration(
        string? databaseUri,
        string? databaseName,
        string? overrideName = null,
        string? overrideValue = null)
    {
        var settings = new Dictionary<string, string?>
        {
            [$"{MongoOptions.SectionName}:DatabaseUri"] = databaseUri,
            [$"{MongoOptions.SectionName}:DatabaseName"] = databaseName,
        };

        if (overrideName is not null)
        {
            settings[$"{MongoOptions.SectionName}:{overrideName}"] = overrideValue;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
    }
}
