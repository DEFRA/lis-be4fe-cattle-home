// <copyright file="CorrelationIdEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Middleware;

using System.Net;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.MetaData;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;
using Defra.Livestock.Sdk.Core.Middleware.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Proves the production pipeline enforces x-cdp-request-id on every /api endpoint and leaves health and OpenAPI alone.
/// </summary>
public sealed class CorrelationIdEndpointsTest : IClassFixture<CorrelationIdEndpointsTest.KeyedFactory>
{
    private readonly KeyedFactory factory;

    public CorrelationIdEndpointsTest(KeyedFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public void EveryApiEndpointRequiresTheCorrelationId()
    {
        // Arrange & Act
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true)
            .ToList();

        // Assert
        endpoints.ShouldNotBeEmpty();
        endpoints.ShouldAllBe(endpoint => endpoint.Metadata.GetMetadata<IgnoreCorrelationIdCheck>() == null);
    }

    [Theory]
    [InlineData("/api/users/alice/cphs")]
    [InlineData("/api/cphs/22/001/0001")]
    [InlineData("/api/cattle/UK200000000001")]
    public async Task ApiRequestWithoutTheCorrelationIdShouldBeRejectedWith400(string path)
    {
        // Arrange
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(RequestHeaderNames.ApiKey, TestAuthentication.ApiKey);

        // Act
        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var document =
            JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var error = document.RootElement.GetProperty("error");
        error.GetProperty("code").GetString().ShouldBe("missing_header");
        error.GetProperty("details").GetProperty("header").GetString().ShouldBe(RequestHeaderNames.CdpRequestId);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/v1")]
    public async Task HealthAndOpenApiShouldNotNeedTheCorrelationId(string path)
    {
        // Arrange & Act
        var response = await factory.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public sealed class KeyedFactory : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting($"{ApiKeyAuthenticationOptions.SectionName}:Keys:0", TestAuthentication.ApiKey);
        }
    }
}
