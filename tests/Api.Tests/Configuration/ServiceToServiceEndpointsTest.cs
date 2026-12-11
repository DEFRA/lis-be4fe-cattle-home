// <copyright file="ServiceToServiceEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using System.Net;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Constants;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;
using Defra.Livestock.Sdk.Core.Middleware.Headers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

public sealed class ServiceToServiceEndpointsTest(ServiceToServiceEndpointsTest.KeyedFactory factory)
    : IClassFixture<ServiceToServiceEndpointsTest.KeyedFactory>
{
    [Fact]
    public void EveryApiEndpointRequiresTheServiceToServicePolicy()
    {
        // Act
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true)
            .ToList();

        // Assert
        endpoints.ShouldNotBeEmpty();

        endpoints.ShouldAllBe(endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
            .Any(data => data.Policy == AuthPolicyConstants.ServiceToService));

        endpoints.ShouldAllBe(endpoint =>
            endpoint.Metadata.GetOrderedMetadata<ProducesResponseTypeMetadata>()
                .Any(metadata => metadata.StatusCode == StatusCodes.Status401Unauthorized));
    }

    [Theory]
    [InlineData("/api/users/alice/cphs")]
    [InlineData("/api/users/0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51")]
    [InlineData("/api/cphs/22/001/0001")]
    [InlineData("/api/cphs/22/001/0001/cattle")]
    [InlineData("/api/cphs/22/001/0001/ear-tags")]
    [InlineData("/api/cattle/UK200000000001")]
    [InlineData("/api/ear-tags/UK200000000001")]
    public async Task ApiRequestWithoutTheKeyShouldBeRejected(string path)
    {
        // Act
        var response = await CreateCorrelatedClient().GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task ApiRequestWithTheWrongKeyShouldBeRejected()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/cphs/22/001/0001");

        request.Headers.Add("x-api-key", "not-the-key");

        // Act
        var response = await CreateCorrelatedClient().SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/openapi/v1.json")]
    public async Task HealthAndOpenApiShouldStayAnonymous(string path)
    {
        // Act
        var response = await factory.CreateClient().GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // The correlation check runs before authentication, so these requests carry the header to reach it.
    private HttpClient CreateCorrelatedClient()
    {
        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add(RequestHeaderNames.CdpRequestId, "corr-auth-test");

        return client;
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
