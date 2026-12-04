// <copyright file="CattleApiRequestHeadersTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Middleware;

using System.Net;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;
using Defra.Livestock.Sdk.Core.Middleware.Headers;
using Defra.Livestock.Sdk.Strategies.Operations.Http.Rest.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Proves the production wiring: a request to the BE4FE reaches the cattle API through the SDK client
/// carrying the propagated x-cdp-request-id and the configured x-api-key, never the caller's own key.
/// </summary>
public sealed class CattleApiRequestHeadersTest
{
    [Fact]
    public async Task OutboundCattleApiRequestShouldCarryTheCorrelationIdAndApiKey()
    {
        // Arrange
        var handler = new StubHttpMessageHandler().RespondWith(HttpStatusCode.OK, "[]");
        await using var factory = new HeaderCaptureFactory(handler);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(RequestHeaderNames.CdpRequestId, "corr-12345");
        client.DefaultRequestHeaders.Add("x-api-key", "inbound-key");

        // Act
        var response = await client.GetAsync(
            "/api/cphs/22/001/0001/cattle?sex=female",
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var outbound = handler.Requests.ShouldHaveSingleItem();
#pragma warning disable S8969
        outbound.RequestUri!.ToString().ShouldBe("http://cattle-api.test/v1/holdings/22/001/0001/cattle?sex=female");
#pragma warning restore S8969
        outbound.Headers.GetValues(RequestHeaderNames.CdpRequestId).ShouldBe(["corr-12345"]);
        outbound.Headers.GetValues("x-api-key").ShouldBe(["configured-key"]);
    }

    [Fact]
    public async Task RequestWithoutTheCorrelationIdShouldBeRejectedBeforeCallingTheCattleApi()
    {
        // Arrange
        var handler = new StubHttpMessageHandler().RespondWith(HttpStatusCode.OK, "[]");
        await using var factory = new HeaderCaptureFactory(handler);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-api-key", "inbound-key");

        // Act
        var response = await client.GetAsync("/api/cphs/22/001/0001/cattle", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain(
            "missing_header");
        handler.Requests.ShouldBeEmpty();
    }

    private sealed class HeaderCaptureFactory(StubHttpMessageHandler handler) : ApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseSetting("CattleApi:BaseUrl", "http://cattle-api.test/");
            builder.UseSetting("CattleApi:ApiKey", "configured-key");
            builder.UseSetting("ApiKeyAuthentication:Keys:0", "inbound-key");

            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient<IRestHttpClient, RestHttpClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => handler);
            });
        }
    }
}
