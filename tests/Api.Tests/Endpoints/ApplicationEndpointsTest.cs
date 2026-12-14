// <copyright file="ApplicationEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Endpoints;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Health;
using Defra.Livestock.Sdk.Core.Middleware.Headers;

public class ApplicationEndpointsTest(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Fact]
    public async Task GetHealthShouldReturnHealthy()
    {
        // Act
        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var health = await response.Content.ReadFromJsonAsync<HealthStatus>(TestContext.Current.CancellationToken);

        health.ShouldNotBeNull();
        health.Status.ShouldBe("Healthy");
    }

    [Fact]
    public async Task GetOpenApiDocumentShouldReturnDocumentedSpecification()
    {
        // Act
        var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        await using var stream = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        using var document =
            await JsonDocument.ParseAsync(stream, cancellationToken: TestContext.Current.CancellationToken);

        var info = document.RootElement.GetProperty("info");

        info.GetProperty("title").GetString().ShouldBe("Cattle Home API");
        info.GetProperty("version").GetString().ShouldBe("v1");
        info.GetProperty("description").GetString().ShouldBe(
            "BE4FE API surface for the cattle-home Node application, including cached CPH, cattle list, and cattle detail lookups.");

        document.RootElement.GetProperty("paths").TryGetProperty("/api/users/{userId}/cphs", out _).ShouldBeTrue();
        document.RootElement.GetProperty("paths").TryGetProperty("/api/cphs", out _).ShouldBeTrue();

        var searchHoldings = document.RootElement.GetProperty("paths").GetProperty("/api/cphs").GetProperty("get");

        searchHoldings.GetProperty("operationId").GetString().ShouldBe("SearchHoldings");

        var userDetails = document.RootElement.GetProperty("paths").GetProperty("/api/users/{userId}")
            .GetProperty("get");

        userDetails.GetProperty("operationId").GetString().ShouldBe("GetUserDetails");
        userDetails.GetProperty("summary").GetString().ShouldBe("Gets a user's details and associated CPHs.");
        userDetails.GetProperty("responses").TryGetProperty("404", out _).ShouldBeTrue();
        userDetails.GetProperty("responses").TryGetProperty("401", out _).ShouldBeTrue();
        userDetails.GetProperty("security")[0].TryGetProperty("ApiKey", out _).ShouldBeTrue();

        var apiKey = document.RootElement.GetProperty("components").GetProperty("securitySchemes")
            .GetProperty("ApiKey");

        apiKey.GetProperty("type").GetString().ShouldBe("apiKey");
        apiKey.GetProperty("in").GetString().ShouldBe("header");
        apiKey.GetProperty("name").GetString().ShouldBe("x-api-key");

        var correlationHeader = searchHoldings.GetProperty("parameters").EnumerateArray()
            .Single(parameter => parameter.GetProperty("name").GetString() == RequestHeaderNames.CorrelationId);

        correlationHeader.GetProperty("in").GetString().ShouldBe("header");
        correlationHeader.GetProperty("required").GetBoolean().ShouldBeTrue();

        var health = document.RootElement.GetProperty("paths").GetProperty("/health").GetProperty("get");

        health.TryGetProperty("security", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task GetScalarUiShouldReturnInteractiveDocumentation()
    {
        // Act
        var response = await client.GetAsync("/scalar/v1", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var content = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        content.ShouldContain("Scalar API Reference");
    }
}
