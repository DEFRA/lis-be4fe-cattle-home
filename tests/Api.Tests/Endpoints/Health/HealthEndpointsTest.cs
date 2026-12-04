// <copyright file="HealthEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Endpoints.Health;

using System.Net;
using System.Net.Http.Json;
using Defra.Livestock.Be4Fe.Api.Endpoints.Health;
using Defra.Livestock.Be4Fe.Api.MetaData;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using HealthStatusModel = Defra.Livestock.Be4Fe.Api.Models.Health.HealthStatus;

public class HealthEndpointsTest : IClassFixture<ApiFactory>
{
    private readonly ApiFactory factory;
    private readonly HttpClient client;

    public HealthEndpointsTest(ApiFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealthShouldReturnOkAndHealthStatusObject()
    {
        // Act
        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");

        var content =
            await response.Content.ReadFromJsonAsync<HealthStatusModel>(TestContext.Current.CancellationToken);
        content.ShouldNotBeNull();
        content.Status.ShouldBe("Healthy");
    }

    [Fact]
    public async Task GetHealthShouldBypassApiKeyAndCorrelationIdValidation()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Clear();

        // Act
        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var content =
            await response.Content.ReadFromJsonAsync<HealthStatusModel>(TestContext.Current.CancellationToken);
        content.ShouldNotBeNull();
        content.Status.ShouldBe("Healthy");
    }

    [Fact]
    public async Task HealthCheckServiceShouldReportHealthyStatus()
    {
        // Arrange
        using var scope = factory.Services.CreateScope();
        var healthCheckService = scope.ServiceProvider.GetRequiredService<HealthCheckService>();

        // Act
        var report = await healthCheckService.CheckHealthAsync(TestContext.Current.CancellationToken);

        // Assert
        report.Status.ShouldBe(HealthStatus.Healthy);
    }

    [Fact]
    public void UseHealthEndpointsShouldRegisterHealthRouteWithExpectedMetadata()
    {
        // Arrange & Act
        var endpointDataSource = factory.Services.GetRequiredService<EndpointDataSource>();
        var healthEndpoint = endpointDataSource.Endpoints
            .OfType<RouteEndpoint>()
            .FirstOrDefault(e => e.RoutePattern.RawText is "health" or "/health");

        // Assert
        healthEndpoint.ShouldNotBeNull();
        healthEndpoint.Metadata.GetMetadata<IgnoreCorrelationIdCheck>().ShouldNotBeNull();
        healthEndpoint.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName.ShouldBe(OpenApiMetadata.Get.Name);
    }
}
