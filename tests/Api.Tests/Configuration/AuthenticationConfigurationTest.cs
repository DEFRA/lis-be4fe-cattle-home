// <copyright file="AuthenticationConfigurationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Constants;
using Defra.Livestock.Be4Fe.Api.Middleware;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class AuthenticationConfigurationTest
{
    [Fact]
    public async Task AddServiceToServiceAuthenticationShouldRegisterConfiguredApiKeySchemeAndPolicy()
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

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddServiceToServiceAuthentication(configuration);

        await using var provider = services.BuildServiceProvider();

        // Act
        var scheme = await provider.GetRequiredService<IAuthenticationSchemeProvider>()
            .GetSchemeAsync(ApiKeyAuthenticationOptions.SchemeName);

        var options = provider.GetRequiredService<IOptionsMonitor<ApiKeyAuthenticationOptions>>()
            .Get(ApiKeyAuthenticationOptions.SchemeName);

        var policy = await provider.GetRequiredService<IAuthorizationPolicyProvider>()
            .GetPolicyAsync(AuthPolicyConstants.ServiceToService);

        // Assert
        scheme.ShouldNotBeNull();
        scheme.Name.ShouldBe(ApiKeyAuthenticationOptions.SchemeName);
        scheme.HandlerType.ShouldBe(typeof(ApiKeyAuthenticationHandler));

        options.HeaderName.ShouldBe("x-service-key");
        options.Keys.ShouldBe(["first-key", "second-key"]);

        policy.ShouldNotBeNull();
        policy.AuthenticationSchemes.ShouldContain(ApiKeyAuthenticationOptions.SchemeName);
        policy.Requirements.ShouldContain(requirement => requirement is DenyAnonymousAuthorizationRequirement);
    }

    [Fact]
    public void AddServiceToServiceAuthenticationShouldKeepEmptyKeysWhenNoKeysAreConfigured()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddServiceToServiceAuthentication(new ConfigurationBuilder().Build());

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptionsMonitor<ApiKeyAuthenticationOptions>>()
            .Get(ApiKeyAuthenticationOptions.SchemeName);

        // Assert
        options.HeaderName.ShouldBe(new ApiKeyAuthenticationOptions().HeaderName);
        options.Keys.ShouldBeEmpty();
    }
}
