// <copyright file="EarTagsEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Endpoints.EarTags;

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;

public sealed class EarTagsEndpointsTest : LookupTestSupport
{
    [Fact]
    public async Task GetEarTagsForHoldingShouldPassThroughOptionalStatus()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync(
            "/api/cphs/12/345/6789/ear-tags?status=NEW", TestContext.Current.CancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            SerializerOptions, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        payload.ShouldNotBeNull();
        payload.Source.ShouldBe("cattle-api");
        payload.CachedUntilUtc.ShouldNotBeNull();
        payload.Data.Count.ShouldBe(1);
        payload.Data[0].Tag.ShouldBe("UK123");
        payload.Data[0].Status.ShouldBe("NEW");
        factory.HoldingClient.LastCph.ShouldBe("12/345/6789");
        factory.HoldingClient.LastEarTagStatus.ShouldBe("NEW");
        factory.HoldingClient.LastCattleApiUri.ShouldBe(
            "http://cattle-api.test/v1/holdings/12/345/6789/ear-tags?status=NEW");
    }

    [Fact]
    public async Task GetEarTagsForHoldingShouldOmitStatusWhenNotProvided()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync(
            "/api/cphs/12/345/6789/ear-tags", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        factory.HoldingClient.LastEarTagStatus.ShouldBeNull();
        factory.HoldingClient.LastCattleApiUri.ShouldBe(
            "http://cattle-api.test/v1/holdings/12/345/6789/ear-tags");
    }

    [Fact]
    public async Task GetEarTagShouldReturnFullDetailsAndEscapeTheTagPathSegment()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/ear-tags/uk%2012", TestContext.Current.CancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<CachedLookupResponse<EarTagDetails>>(
            SerializerOptions, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        payload.ShouldNotBeNull();
        payload.Source.ShouldBe("cattle-api");
        payload.CachedUntilUtc.ShouldNotBeNull();
        payload.Data.Tag.ShouldBe("uk 12");
        payload.Data.Cph.ShouldBe("22/001/0001");
        payload.Data.Status.ShouldBe("NEW");
        payload.Data.IsAvailable.ShouldBeTrue();
        payload.Data.Herd.ShouldBe("Oakfield");
        payload.Data.OrderType.ShouldBe("Primary");
        payload.Data.OrderDate.ShouldBe(DateTimeOffset.Parse(
            "2024-01-02T03:04:05+00:00", CultureInfo.InvariantCulture));
        payload.Data.StatusReason.ShouldBeNull();
        payload.Data.StatusChangedBy.ShouldBeNull();
        payload.Data.ReprintCount.ShouldBe(2);

        factory.HoldingClient.LastEarTag.ShouldBe("uk 12");
        factory.HoldingClient.LastCattleApiUri.ShouldBe("http://cattle-api.test/v1/ear-tags/uk%2012");
    }

    [Fact]
    public async Task GetEarTagShouldCacheDetailsSeparatelyForEachTag()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();
        var token = TestContext.Current.CancellationToken;

        // Act
        var first = await client.GetFromJsonAsync<CachedLookupResponse<EarTagDetails>>(
            "/api/ear-tags/uk%2012", SerializerOptions, token);
        var other = await client.GetFromJsonAsync<CachedLookupResponse<EarTagDetails>>(
            "/api/ear-tags/UK123", SerializerOptions, token);
        var cached = await client.GetFromJsonAsync<CachedLookupResponse<EarTagDetails>>(
            "/api/ear-tags/uk%2012", SerializerOptions, token);

        // Assert
        first.ShouldNotBeNull();
        other.ShouldNotBeNull();
        cached.ShouldNotBeNull();

        first.Source.ShouldBe("cattle-api");
        other.Source.ShouldBe("cattle-api");
        other.Data.Tag.ShouldBe("UK123");

        cached.Source.ShouldBe("cache");
        cached.CachedUntilUtc.ShouldBe(first.CachedUntilUtc);
        cached.Data.ShouldBeEquivalentTo(first.Data);

        factory.HoldingClient.EarTagDetailCallCount.ShouldBe(2);
    }

    [Fact]
    public async Task GetEarTagsForHoldingShouldCacheEachStatusAndHoldingSeparately()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();
        var token = TestContext.Current.CancellationToken;
        const string holding = "/api/cphs/12/345/6789/ear-tags";

        // Act
        var unfiltered = await client.GetFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            holding, SerializerOptions, token);
        var newTags = await client.GetFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            holding + "?status=NEW", SerializerOptions, token);
        var usedTags = await client.GetFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            holding + "?status=USED", SerializerOptions, token);
        var otherHolding = await client.GetFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            "/api/cphs/12/345/6790/ear-tags?status=NEW", SerializerOptions, token);
        var cachedNew = await client.GetFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            holding + "?status=NEW", SerializerOptions, token);
        var cachedUnfiltered = await client.GetFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            holding + "?status=", SerializerOptions, token);

        // Assert
        unfiltered.ShouldNotBeNull();
        newTags.ShouldNotBeNull();
        usedTags.ShouldNotBeNull();
        otherHolding.ShouldNotBeNull();
        cachedNew.ShouldNotBeNull();
        cachedUnfiltered.ShouldNotBeNull();
        unfiltered.Source.ShouldBe("cattle-api");
        unfiltered.Data.Count.ShouldBe(2);
        newTags.Source.ShouldBe("cattle-api");
        newTags.Data.Single().Status.ShouldBe("NEW");
        usedTags.Source.ShouldBe("cattle-api");
        usedTags.Data.Single().Status.ShouldBe("USED");
        otherHolding.Source.ShouldBe("cattle-api");
        cachedNew.Source.ShouldBe("cache");
        cachedNew.CachedUntilUtc.ShouldBe(newTags.CachedUntilUtc);
        cachedNew.Data.ShouldBeEquivalentTo(newTags.Data);
        cachedUnfiltered.Source.ShouldBe("cache");
        cachedUnfiltered.Data.ShouldBeEquivalentTo(unfiltered.Data);
        factory.HoldingClient.EarTagListCallCount.ShouldBe(4);
    }

    [Theory]
    [InlineData("new")]
    [InlineData("NEW%26status%3DUSED")]
    [InlineData("INVALID")]
    public async Task InvalidStatusShouldStillReachTheCattleApiWhenValidStatusIsCached(string status)
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();
        var token = TestContext.Current.CancellationToken;
        const string holding = "/api/cphs/12/345/6789/ear-tags";

        // Act
        var valid = await client.GetAsync(holding + "?status=NEW", token);
        var invalid = await client.GetAsync(holding + "?status=" + status, token);
        var repeatedInvalid = await client.GetAsync(holding + "?status=" + status, token);

        // Assert
        valid.StatusCode.ShouldBe(HttpStatusCode.OK);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        repeatedInvalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        factory.HoldingClient.EarTagListCallCount.ShouldBe(3);
    }

    [Fact]
    public async Task WhitespaceStatusShouldReturnCachedUnfilteredList()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();
        var token = TestContext.Current.CancellationToken;
        const string holding = "/api/cphs/12/345/6789/ear-tags";

        // Act
        var unfiltered = await client.GetAsync(holding, token);
        var whitespace = await client.GetAsync(holding + "?status=%20", token);

        // Assert
        unfiltered.StatusCode.ShouldBe(HttpStatusCode.OK);
        whitespace.StatusCode.ShouldBe(HttpStatusCode.OK);
        factory.HoldingClient.EarTagListCallCount.ShouldBe(1);
    }

    [Fact]
    public async Task EmptyEarTagListsShouldNotBeCached()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();
        var token = TestContext.Current.CancellationToken;
        const string path = "/api/cphs/12/345/6789/ear-tags?status=CANCELLED";

        // Act
        var first = await client.GetFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            path, SerializerOptions, token);
        var second = await client.GetFromJsonAsync<CachedLookupResponse<List<EarTagSummary>>>(
            path, SerializerOptions, token);

        // Assert
        first.ShouldNotBeNull();
        second.ShouldNotBeNull();
        first.Data.ShouldBeEmpty();
        first.CachedUntilUtc.ShouldBeNull();
        second.Source.ShouldBe("cattle-api");
        factory.HoldingClient.EarTagListCallCount.ShouldBe(2);
    }

    [Theory]
    [InlineData("/api/cphs/12/345/6789/ear-tags?status=INVALID", HttpStatusCode.BadRequest)]
    [InlineData("/api/ear-tags/UNKNOWN123", HttpStatusCode.NotFound)]
    [InlineData("/api/ear-tags/UNAVAILABLE123", HttpStatusCode.ServiceUnavailable)]
    public async Task EarTagEndpointsShouldNotCacheDownstreamErrors(string path, HttpStatusCode status)
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();
        var token = TestContext.Current.CancellationToken;

        // Act
        var first = await client.GetAsync(path, token);
        var second = await client.GetAsync(path, token);

        // Assert
        first.StatusCode.ShouldBe(status);
        second.StatusCode.ShouldBe(status);
        (factory.HoldingClient.EarTagListCallCount + factory.HoldingClient.EarTagDetailCallCount).ShouldBe(2);
    }

    [Theory]
    [InlineData("/api/cphs/12/345/6789/ear-tags?status=INVALID", HttpStatusCode.BadRequest)]
    [InlineData("/api/ear-tags/UNKNOWN123", HttpStatusCode.NotFound)]
    [InlineData("/api/ear-tags/UNAVAILABLE123", HttpStatusCode.ServiceUnavailable)]
    public async Task EarTagEndpointsShouldMapDownstreamErrors(string path, HttpStatusCode expectedStatus)
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(expectedStatus);
    }

    [Fact]
    public async Task MarkEarTagUsedRouteShouldNotBeMapped()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.PostAsync(
            "/api/ear-tags/UK123/use", null, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task EarTagEndpointsShouldRequireAuthentication()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("x-cdp-request-id", "corr-eartag-auth");

        // Act
        var response = await client.GetAsync("/api/ear-tags/UK123", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
