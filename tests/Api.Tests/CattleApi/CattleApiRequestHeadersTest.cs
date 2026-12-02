// <copyright file="CattleApiRequestHeadersTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.CattleApi;

using System.Net;
using Defra.Livestock.Be4Fe.Api;
using Defra.Livestock.Sdk.Api.Strategies.Abstractions.Operations.Http.Rest.Client;
using Defra.Livestock.Sdk.Api.Strategies.Operations.Http.Rest.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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
        var handler = new StubHttpMessageHandler().RespondWith(HttpStatusCode.OK, "[]");
        await using var factory = new HeaderCaptureFactory(handler);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-cdp-request-id", "corr-12345");
        client.DefaultRequestHeaders.Add("x-api-key", "inbound-key");

        var response = await client.GetAsync(
            "/api/cphs/22/001/0001/cattle?sex=female",
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var outbound = handler.Requests.ShouldHaveSingleItem();
        outbound.RequestUri!.ToString().ShouldBe("http://cattle-api.test/v1/holdings/22/001/0001/cattle?sex=female");
        outbound.Headers.GetValues("x-cdp-request-id").ShouldBe(["corr-12345"]);
        outbound.Headers.GetValues("x-api-key").ShouldBe(["configured-key"]);
    }

    [Fact]
    public async Task RequestWithoutTheCorrelationIdShouldBeRejectedBeforeCallingTheCattleApi()
    {
        var handler = new StubHttpMessageHandler().RespondWith(HttpStatusCode.OK, "[]");
        await using var factory = new HeaderCaptureFactory(handler);
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-api-key", "inbound-key");

        var response = await client.GetAsync("/api/cphs/22/001/0001/cattle", TestContext.Current.CancellationToken);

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
