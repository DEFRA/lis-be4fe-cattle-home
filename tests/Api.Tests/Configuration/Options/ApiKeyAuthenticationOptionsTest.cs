// <copyright file="ApiKeyAuthenticationOptionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration.Options;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Sdk.Core.Middleware.Headers;
using Microsoft.Extensions.Configuration;

public sealed class ApiKeyAuthenticationOptionsTest
{
    [Fact]
    public void ApiKeyAuthenticationOptionsShouldHaveDefaultValues()
    {
        // Arrange & Act
        var options = new ApiKeyAuthenticationOptions();

        // Assert
        ApiKeyAuthenticationOptions.SchemeName.ShouldBe("ApiKey");
        ApiKeyAuthenticationOptions.SectionName.ShouldBe("ApiKeyAuthentication");

        options.HeaderName.ShouldBe(RequestHeaderNames.ApiKey);
        options.Keys.ShouldBeEmpty();
    }

    [Fact]
    public void ApiKeyAuthenticationOptionsShouldBindHeaderAndMultipleKeysFromConfiguration()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ApiKeyAuthentication:HeaderName"] = "x-service-key",
                ["ApiKeyAuthentication:Keys:0"] = "first-key",
                ["ApiKeyAuthentication:Keys:1"] = "second-key",
            })
            .Build();

        var options = new ApiKeyAuthenticationOptions();

        // Act
        configuration.GetRequiredSection(ApiKeyAuthenticationOptions.SectionName).Bind(options);

        // Assert
        options.HeaderName.ShouldBe("x-service-key");
        options.Keys.ShouldBe(["first-key", "second-key"]);
    }
}
