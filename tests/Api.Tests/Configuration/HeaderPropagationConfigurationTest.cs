// <copyright file="HeaderPropagationConfigurationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Microsoft.AspNetCore.HeaderPropagation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public sealed class HeaderPropagationConfigurationTest
{
    [Theory]
    [InlineData("x-cdp-request-id", 1)]
    [InlineData(null, 0)]
    [InlineData("", 0)]
    [InlineData("  ", 0)]
    public void ConfigureHeaderPropagationShouldRegisterOnlyConfiguredNonBlankHeader(
        string? traceHeader,
        int expectedHeaderCount)
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["TraceHeader"] = traceHeader, })
            .Build();

        var services = new ServiceCollection();

        // Act
        services.ConfigureHeaderPropagation(configuration);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<HeaderPropagationOptions>>().Value;

        // Assert
        options.Headers.Count.ShouldBe(expectedHeaderCount);
    }
}
