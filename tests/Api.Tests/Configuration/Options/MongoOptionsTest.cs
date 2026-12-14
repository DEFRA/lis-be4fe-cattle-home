// <copyright file="MongoOptionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration.Options;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class MongoOptionsTest
{
    [Fact]
    public void MongoOptionsShouldBindRequiredSettings()
    {
        // Arrange
        var configuration = CreateConfiguration("mongodb://mongo.test/db", "cattle-home");

        // Act
        var options = CreateValidatedOptions(configuration);

        // Assert
        MongoOptions.SectionName.ShouldBe("Mongo");

        options.DatabaseUri.ShouldBe("mongodb://mongo.test/db");
        options.DatabaseName.ShouldBe("cattle-home");
    }

    [Theory]
    [InlineData(null, "cattle-home")]
    [InlineData("", "cattle-home")]
    [InlineData(" ", "cattle-home")]
    [InlineData("mongodb://mongo.test/db", null)]
    [InlineData("mongodb://mongo.test/db", "")]
    [InlineData("mongodb://mongo.test/db", " ")]
    public void MongoOptionsShouldRejectMissingRequiredSettings(string? databaseUri, string? databaseName)
    {
        // Arrange
        var configuration = CreateConfiguration(databaseUri, databaseName);

        // Act & Assert
        Should.Throw<OptionsValidationException>(() => CreateValidatedOptions(configuration));
    }

    private static IConfiguration CreateConfiguration(string? databaseUri, string? databaseName) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Mongo:DatabaseUri"] = databaseUri, ["Mongo:DatabaseName"] = databaseName,
            })
            .Build();

    private static MongoOptions CreateValidatedOptions(IConfiguration configuration)
    {
        var services = new ServiceCollection();

        services.AddOptions<MongoOptions>()
            .Bind(configuration.GetRequiredSection(MongoOptions.SectionName))
            .ValidateDataAnnotations();

        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<MongoOptions>>().Value;
    }
}
