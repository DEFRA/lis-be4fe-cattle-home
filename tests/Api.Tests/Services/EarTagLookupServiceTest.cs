// <copyright file="EarTagLookupServiceTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Services;

using System.Globalization;
using System.Net;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Strategies.Operations.Resilience.CircuitBreaker.Options;
using Microsoft.Extensions.Logging.Abstractions;

public sealed class EarTagLookupServiceTest : LookupTestSupport
{
    private const string EarTagList = """
                                      [
                                        {"tag":"UK123","status":"NEW"},
                                        {"tag":"UK456","status":"USED"}
                                      ]
                                      """;

    private const string FullEarTag = """
                                      {
                                        "tag":"uk 12",
                                        "cph":"22/001/0001",
                                        "status":"NEW",
                                        "isAvailable":true,
                                        "herd":"Oakfield",
                                        "orderType":"Primary",
                                        "orderDate":"2024-01-02T03:04:05+00:00",
                                        "statusReason":null,
                                        "statusChangedBy":"operator",
                                        "reprintCount":2
                                      }
                                      """;

    private readonly StubHttpMessageHandler handler = new();
    private readonly ICachedDataService cache = CreateCachedDataService();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetEarTagsForHoldingShouldOmitMissingEmptyOrWhitespaceStatus(string? status)
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, "[]");
        handler.RespondWith(HttpStatusCode.OK, "[]");

        var service = CreateService();

        // Act
        var response = await service.GetEarTagsForHoldingAsync(
            "12/345/6789", status, TestContext.Current.CancellationToken);

        var repeatedResponse = await CreateService().GetEarTagsForHoldingAsync(
            "12/345/6789", status, TestContext.Current.CancellationToken);

        // Assert
        response.Data.ShouldBeEmpty();
        repeatedResponse.Data.ShouldBeEmpty();
        response.CachedUntilUtc.ShouldBeNull();
        repeatedResponse.CachedUntilUtc.ShouldBeNull();

        handler.Requests.Count.ShouldBe(2);
        handler.Requests.ShouldAllBe(request => request.RequestUri!.ToString() ==
                                                "http://cattle-api.test/v1/holdings/12/345/6789/ear-tags");
    }

    [Fact]
    public async Task GetEarTagsForHoldingShouldNormalizeHoldingAndMapSummaryFields()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, EarTagList);

        var service = CreateService();

        // Act
        var response = await service.GetEarTagsForHoldingAsync(
            "  12/345/6789  ", "NEW & USED", TestContext.Current.CancellationToken);

        // Assert
        response.Source.ShouldBe("cattle-api");
        response.Data.Count.ShouldBe(2);
        response.Data[0].Tag.ShouldBe("UK123");
        response.Data[0].Status.ShouldBe("NEW");
        response.Data[1].Tag.ShouldBe("UK456");
        response.Data[1].Status.ShouldBe("USED");

        handler.Requests.ShouldHaveSingleItem().RequestUri!.AbsoluteUri.ShouldBe(
            "http://cattle-api.test/v1/holdings/12/345/6789/ear-tags?status=NEW%20%26%20USED");
    }

    [Fact]
    public async Task GetEarTagsForHoldingShouldKeepInvalidStatusCacheKeysDistinct()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, EarTagList);
        handler.RespondWith(HttpStatusCode.BadRequest, "{\"title\":\"Bad Request\",\"status\":400}");

        var service = CreateService();

        // Act
        await service.GetEarTagsForHoldingAsync("12/345/6789", "NEW", TestContext.Current.CancellationToken);

        var secondService = CreateService();

        var exception = await Should.ThrowAsync<ArgumentException>(() => secondService.GetEarTagsForHoldingAsync(
            "12/345/6789", "new", TestContext.Current.CancellationToken));

        // Assert
        exception.ParamName.ShouldBe("status");

        handler.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task GetEarTagsForHoldingShouldReturnCachedDataWithoutCallingCattleApi()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, EarTagList);

        var service = CreateService();

        // Act
        var firstResponse = await service.GetEarTagsForHoldingAsync(
            "12/345/6789", "USED", TestContext.Current.CancellationToken);

        var cachedResponse = await service.GetEarTagsForHoldingAsync(
            "12/345/6789", "USED", TestContext.Current.CancellationToken);

        // Assert
        firstResponse.Source.ShouldBe("cattle-api");
        cachedResponse.Source.ShouldBe("cache");
        cachedResponse.Data.ShouldBeEquivalentTo(firstResponse.Data);

        handler.Requests.ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    public async Task GetEarTagsForHoldingShouldMapBadRequestToArgumentException(HttpStatusCode statusCode)
    {
        // Arrange
        handler.RespondWith(statusCode, "{\"title\":\"Bad Request\",\"status\":400}");

        var service = CreateService();

        // Act
        var exception = await Should.ThrowAsync<ArgumentException>(() => service.GetEarTagsForHoldingAsync(
            "12/345/6789", "INVALID", TestContext.Current.CancellationToken));

        // Assert
        exception.ParamName.ShouldBe("status");
    }

    [Fact]
    public async Task GetEarTagsForHoldingShouldMapNotFoundToHoldingNotFoundException()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.NotFound);

        var service = CreateService();

        // Act
        var exception = await Should.ThrowAsync<HoldingNotFoundException>(() => service.GetEarTagsForHoldingAsync(
            "12/345/6789", cancellationToken: TestContext.Current.CancellationToken));

        // Assert
        exception.Cph.ShouldBe("12/345/6789");
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetEarTagsForHoldingShouldMapServiceUnavailableAndPropagateOtherResponseErrors(
        HttpStatusCode statusCode)
    {
        // Arrange
        handler.RespondWith(statusCode, "{\"title\":\"Upstream error\",\"status\":500}");

        var service = CreateService();

        // Act and Assert
        if (statusCode == HttpStatusCode.ServiceUnavailable)
        {
            await Should.ThrowAsync<ServiceUnavailableException>(() => service.GetEarTagsForHoldingAsync(
                "12/345/6789", cancellationToken: TestContext.Current.CancellationToken));
        }
        else
        {
            await Should.ThrowAsync<RestResponseException>(() => service.GetEarTagsForHoldingAsync(
                "12/345/6789", cancellationToken: TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task GetEarTagsForHoldingShouldMapUnreachableCattleApiToServiceUnavailableException()
    {
        // Arrange
        handler.FailWith(new HttpRequestException("Connection refused."));

        var service = CreateService();

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() => service.GetEarTagsForHoldingAsync(
            "12/345/6789", cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task GetEarTagShouldEscapeTagAndMapAllDetails()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, FullEarTag);

        var service = CreateService();

        // Act
        var response = await service.GetEarTagAsync("uk 12", TestContext.Current.CancellationToken);

        // Assert
        response.Source.ShouldBe("cattle-api");
        response.Data.Tag.ShouldBe("uk 12");
        response.Data.Cph.ShouldBe("22/001/0001");
        response.Data.Status.ShouldBe("NEW");
        response.Data.IsAvailable.ShouldBeTrue();
        response.Data.Herd.ShouldBe("Oakfield");
        response.Data.OrderType.ShouldBe("Primary");
        response.Data.OrderDate.ShouldBe(DateTimeOffset.Parse(
            "2024-01-02T03:04:05+00:00", CultureInfo.InvariantCulture));
        response.Data.StatusReason.ShouldBeNull();
        response.Data.StatusChangedBy.ShouldBe("operator");
        response.Data.ReprintCount.ShouldBe(2);

        handler.Requests.ShouldHaveSingleItem().RequestUri!.AbsoluteUri.ShouldBe(
            "http://cattle-api.test/v1/ear-tags/uk%2012");
    }

    [Fact]
    public async Task GetEarTagShouldPreserveNullOptionalDetails()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, """
                                               {"tag":"UK123","cph":"12/345/6789","status":"NEW","isAvailable":false}
                                               """);

        var service = CreateService();

        // Act
        var details = (await service.GetEarTagAsync("UK123", TestContext.Current.CancellationToken)).Data;

        // Assert
        details.IsAvailable.ShouldBeFalse();
        details.Herd.ShouldBeNull();
        details.OrderType.ShouldBeNull();
        details.OrderDate.ShouldBeNull();
        details.StatusReason.ShouldBeNull();
        details.StatusChangedBy.ShouldBeNull();
        details.ReprintCount.ShouldBeNull();
    }

    [Fact]
    public async Task GetEarTagShouldReturnCachedDetailsWithoutCallingCattleApi()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, FullEarTag);

        var service = CreateService();

        // Act
        var firstResponse = await service.GetEarTagAsync("UK123", TestContext.Current.CancellationToken);
        var cachedResponse = await service.GetEarTagAsync("UK123", TestContext.Current.CancellationToken);

        // Assert
        firstResponse.Source.ShouldBe("cattle-api");
        cachedResponse.Source.ShouldBe("cache");
        cachedResponse.Data.ShouldBeEquivalentTo(firstResponse.Data);

        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task GetEarTagShouldMapNotFoundToEarTagNotFoundException()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.NotFound);

        var service = CreateService();

        // Act and Assert
        var exception = await Should.ThrowAsync<EarTagNotFoundException>(() => service.GetEarTagAsync(
            "UNKNOWN", TestContext.Current.CancellationToken));

        exception.EarTag.ShouldBe("UNKNOWN");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task GetEarTagShouldMapBadRequestAndServiceUnavailable(HttpStatusCode statusCode)
    {
        // Arrange
        handler.RespondWith(statusCode, "{\"title\":\"Bad Request\",\"status\":400}");

        var service = CreateService();

        // Act and Assert
        if (statusCode == HttpStatusCode.BadRequest)
        {
            var exception = await Should.ThrowAsync<ArgumentException>(() => service.GetEarTagAsync(
                "UK123", TestContext.Current.CancellationToken));
            exception.ParamName.ShouldBe("tag");
        }
        else
        {
            await Should.ThrowAsync<ServiceUnavailableException>(() => service.GetEarTagAsync(
                "UK123", TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task GetEarTagShouldMapUnreachableCattleApiToServiceUnavailableException()
    {
        // Arrange
        handler.FailWith(new HttpRequestException("Connection refused."));

        var service = CreateService();

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() => service.GetEarTagAsync(
            "UK123", TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task BothOperationsShouldRejectMissingIdentifiersBeforeCallingDependencies(string? value)
    {
        // Arrange
        var service = CreateService();

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(() => service.GetEarTagsForHoldingAsync(
            value!, cancellationToken: TestContext.Current.CancellationToken));

        await Should.ThrowAsync<ArgumentException>(() => service.GetEarTagAsync(
            value!, TestContext.Current.CancellationToken));

        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetEarTagOperationsShouldUseIndependentCircuitBreakers()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.InternalServerError, "{\"status\":500}");
        handler.RespondWith(HttpStatusCode.InternalServerError, "{\"status\":500}");

        var options = new CattleApiOptions { BaseUrl = "http://cattle-api.test/", ApiKey = "test-key" };
        var circuitBreakerOptions = new CircuitBreakerOptions
        {
            ConsecutiveFailureThreshold = 1, DurationOfBreakMs = 60_000,
        };
        var circuitBreaker = CreateStrategyFactories<EarTagLookupService>(
            options, handler, circuitBreakerOptions).CircuitBreaker;

        EarTagLookupService CreateCallService()
        {
            var restFactory = CreateStrategyFactories<EarTagLookupService>(
                options, handler, circuitBreakerOptions).RestFactory;

            return new EarTagLookupService(
                cache,
                restFactory,
                circuitBreaker,
                options,
                NullLogger<EarTagLookupService>.Instance);
        }

        // Act
        await Should.ThrowAsync<RestResponseException>(() => CreateCallService().GetEarTagsForHoldingAsync(
            "12/345/6789", cancellationToken: TestContext.Current.CancellationToken));

        await Should.ThrowAsync<RestResponseException>(() => CreateCallService().GetEarTagAsync(
            "UK123", TestContext.Current.CancellationToken));

        await Should.ThrowAsync<CircuitBreakerOpenException>(() => CreateCallService().GetEarTagsForHoldingAsync(
            "12/345/6789", cancellationToken: TestContext.Current.CancellationToken));

        await Should.ThrowAsync<CircuitBreakerOpenException>(() => CreateCallService().GetEarTagAsync(
            "UK123", TestContext.Current.CancellationToken));

        // Assert
        handler.Requests.Count.ShouldBe(2);
    }

    private EarTagLookupService CreateService(CircuitBreakerOptions? circuitBreakerOptions = null)
    {
        var options = new CattleApiOptions { BaseUrl = "http://cattle-api.test/", ApiKey = "test-key" };
        var factories = CreateStrategyFactories<EarTagLookupService>(options, handler, circuitBreakerOptions);

        return new EarTagLookupService(
            cache,
            factories.RestFactory,
            factories.CircuitBreaker,
            options,
            NullLogger<EarTagLookupService>.Instance);
    }
}
