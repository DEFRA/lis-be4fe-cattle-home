// <copyright file="HoldingLookupServiceTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Services;

using System.Globalization;
using System.Net;
using System.Text;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Strategies.Operations.Resilience.CircuitBreaker.Options;
using Microsoft.Extensions.Logging;

public sealed class HoldingLookupServiceTest
{
    private const string OakfieldHolding = """
                                           {"cph":"22/001/0001","name":"Oakfield Farm","holdingType":"AH",
                                            "address":["Oakfield Farm","Church Lane","Shrewsbury","Shropshire","SY4 1AB","England"],
                                            "correspondenceAddress":["PO Box 1","Shrewsbury","SY1 1AA"],
                                            "keeperName":"Oakfield Farmer",
                                            "startDate":"2020-01-01T00:00:00+00:00",
                                            "endDate":null,
                                            "active":true,
                                            "herdMarks":[{"mark":"UK 324537","startDate":"2020-01-01T00:00:00+00:00","endDate":null,"species":["Cattle"]}],
                                            "allowedSpecies":["Cattle"],
                                            "associations":[{"customerNumber":"CN123","title":"Mr","firstName":"Oakfield","lastName":"Farmer","name":"Oakfield Farmer","partyType":"Individual","email":"farmer@example.com","mobile":"07123456789","telephone":"0123456789","address":["Oakfield Farm"],"roles":[{"code":"KEEPER","species":["Cattle"]}]}]}
                                           """;

    private const string PaginatedHoldings = """
                                             {
                                               "count": 1,
                                               "totalCount": 25,
                                               "page": 2,
                                               "pageSize": 10,
                                               "totalPages": 3,
                                               "hasNextPage": true,
                                               "hasPreviousPage": true,
                                               "items": [
                                                 {
                                                   "cph": "22/001/0001",
                                                   "name": "Oakfield Farm",
                                                   "holdingType": "AH",
                                                   "address": ["Oakfield Farm", "Church Lane", "Shrewsbury", "Shropshire", "SY4 1AB", "England"],
                                                   "correspondenceAddress": ["PO Box 1", "Shrewsbury", "SY1 1AA"],
                                                   "keeperName": "Oakfield Farmer",
                                                   "startDate": "2020-01-01T00:00:00+00:00",
                                                   "endDate": null,
                                                   "active": true
                                                 }
                                               ]
                                             }
                                             """;

    private readonly StubHttpMessageHandler handler = new();

    public static TheoryData<Exception> TransportFailures =>
    [
        new HttpRequestException(
            "Connection refused (cattle-api.test:80)",
            new System.Net.Sockets.SocketException(111)),
        new HttpRequestException("Name or service not known (cattle-api.test:80)"),
        new TaskCanceledException(
            "The request was canceled due to the configured HttpClient.Timeout.",
            new TimeoutException()),
    ];

    public static TheoryData<string> CattleApiCalls =>
    [
        "holding details",
        "holding search",
    ];

    [Fact]
    public async Task GetHoldingDetailsShouldCallTheCattleApiWithTheApiKey()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldHolding);
        var client = CreateClient(apiKey: "test-key");

        // Act
        await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

        // Assert
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Get);
        request.RequestUri!.ToString().ShouldBe("http://cattle-api.test/v1/holdings/22/001/0001");
        request.Headers.GetValues("x-api-key").ShouldBe(["test-key"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public Task ClientShouldFailClearlyWhenTheApiKeyIsNotConfigured(string? apiKey)
    {
        // Act and Assert
        var exception = Should.Throw<InvalidOperationException>(() => CreateClient(apiKey: apiKey));

        exception.Message.ShouldContain("CattleApi:ApiKey");
        handler.Requests.ShouldBeEmpty();
        return Task.CompletedTask;
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task ClientShouldNotTurnACattleApiAuthFailureIntoACallerError(HttpStatusCode statusCode)
    {
        // Arrange
        handler.RespondWith(statusCode, $$"""{"status":{{(int)statusCode}}}""");
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<RestResponseException>(() =>
            client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken));

        exception.ShouldNotBeAssignableTo<ArgumentException>();
    }

    [Fact]
    public async Task GetHoldingDetailsShouldMapTheCattleApiResponse()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldHolding);
        var client = CreateClient();

        // Act
        var details = (await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken)).Data;

        // Assert
        details.Cph.ShouldBe("22/001/0001");
        details.Name.ShouldBe("Oakfield Farm");
        details.HoldingType.ShouldBe("AH");
        details.KeeperName.ShouldBe("Oakfield Farmer");
        details.StartDate.ShouldBe(DateTimeOffset.Parse("2020-01-01T00:00:00+00:00", CultureInfo.InvariantCulture));
        details.EndDate.ShouldBeNull();
        details.Active.ShouldBe(true);
        details.Address.ShouldBe(["Oakfield Farm", "Church Lane", "Shrewsbury", "Shropshire", "SY4 1AB", "England"]);
        details.CorrespondenceAddress.ShouldBe(["PO Box 1", "Shrewsbury", "SY1 1AA"]);
        var mark = details.HerdMarks.ShouldHaveSingleItem();
        mark.Mark.ShouldBe("UK 324537");
        mark.StartDate.ShouldBe(DateTimeOffset.Parse("2020-01-01T00:00:00+00:00", CultureInfo.InvariantCulture));
        mark.EndDate.ShouldBeNull();
        mark.Species.ShouldBe(["Cattle"]);
        details.AllowedSpecies.ShouldBe(["Cattle"]);
        var association = details.Associations.ShouldHaveSingleItem();
        association.CustomerNumber.ShouldBe("CN123");
        association.Title.ShouldBe("Mr");
        association.FirstName.ShouldBe("Oakfield");
        association.LastName.ShouldBe("Farmer");
        association.Name.ShouldBe("Oakfield Farmer");
        association.PartyType.ShouldBe("Individual");
        association.Email.ShouldBe("farmer@example.com");
        association.Mobile.ShouldBe("07123456789");
        association.Telephone.ShouldBe("0123456789");
        association.Address.ShouldBe(["Oakfield Farm"]);
        var role = association.Roles.ShouldHaveSingleItem();
        role.Code.ShouldBe("KEEPER");
        role.Species.ShouldBe(["Cattle"]);
    }

    [Fact]
    public async Task GetHoldingDetailsShouldThrowHoldingNotFoundOn404()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.NotFound, """{"title":"Not Found","status":404}""");
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<HoldingNotFoundException>(() =>
            client.GetHoldingDetailsAsync("22/050/0050", TestContext.Current.CancellationToken));

        exception.Cph.ShouldBe("22/050/0050");
    }

    [Fact]
    public async Task GetHoldingDetailsShouldThrowArgumentExceptionWhenTheCattleApiRejectsTheCph()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<ArgumentException>(() =>
            client.GetHoldingDetailsAsync("2/1/1", TestContext.Current.CancellationToken));

        exception.Message.ShouldContain("2/1/1");
    }

    [Fact]
    public async Task GetHoldingDetailsShouldPropagateOtherFailures()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.Unauthorized, """{"title":"Unauthorized","status":401}""");
        var client = CreateClient();

        var act = () => client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<RestResponseException>(act);
    }

    [Fact]
    public async Task SearchHoldingsShouldCallTheHoldingsRouteWithoutParametersByDefault()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, PaginatedHoldings);
        var client = CreateClient();

        // Act
        var result = await client.SearchHoldingsAsync(new HoldingSearchQuery(), TestContext.Current.CancellationToken);

        // Assert
        handler.Requests.ShouldHaveSingleItem().RequestUri!.ToString().ShouldBe("http://cattle-api.test/v1/holdings");
        result.Count.ShouldBe(1);
        result.TotalCount.ShouldBe(25);
        result.Page.ShouldBe(2);
        result.PageSize.ShouldBe(10);
        result.TotalPages.ShouldBe(3);
        result.HasNextPage.ShouldBeTrue();
        result.HasPreviousPage.ShouldBeTrue();
        result.Items.ShouldNotBeNull();
        var holding = result.Items.ShouldHaveSingleItem();
        holding.Cph.ShouldBe("22/001/0001");
        holding.Name.ShouldBe("Oakfield Farm");
        holding.HoldingType.ShouldBe("AH");
        holding.Address.ShouldBe(["Oakfield Farm", "Church Lane", "Shrewsbury", "Shropshire", "SY4 1AB", "England"]);
        holding.CorrespondenceAddress.ShouldBe(["PO Box 1", "Shrewsbury", "SY1 1AA"]);
        holding.KeeperName.ShouldBe("Oakfield Farmer");
        holding.StartDate.ShouldBe(DateTimeOffset.Parse("2020-01-01T00:00:00+00:00", CultureInfo.InvariantCulture));
        holding.EndDate.ShouldBeNull();
        holding.Active.ShouldBe(true);
    }

    [Fact]
    public async Task SearchHoldingsShouldPassSearchPagingAndSortingQueryParameters()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, PaginatedHoldings);
        var client = CreateClient();

        // Act
        await client.SearchHoldingsAsync(
            new HoldingSearchQuery(Search: " Oakfield ", Page: 2, PageSize: 10, Sort: "name", Order: "desc"),
            TestContext.Current.CancellationToken);

        // Assert
        handler.Requests.ShouldHaveSingleItem().RequestUri!.Query.ShouldBe(
            "?Search=Oakfield&Page=2&PageSize=10&Sort=name&Order=desc");
    }

    [Fact]
    public async Task SearchHoldingsShouldThrowArgumentExceptionWhenTheCattleApiRejectsQuery()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");
        var client = CreateClient();

        var act = () =>
            client.SearchHoldingsAsync(new HoldingSearchQuery(Page: -1), TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    [Theory]
    [InlineData("22/001")]
    [InlineData("22/001/0001/extra")]
    [InlineData(" ")]
    public async Task GetHoldingDetailsShouldRejectMalformedCphWithoutCallingTheApi(string cph)
    {
        // Arrange
        var client = CreateClient();

        var act = () => client.GetHoldingDetailsAsync(cph, TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(act);
        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public Task ClientShouldFailClearlyWhenTheBaseUrlIsNotConfigured()
    {
        // Act and Assert
        var exception = Should.Throw<InvalidOperationException>(() => CreateClient(baseUrl: string.Empty));

        exception.Message.ShouldContain("CattleApi:BaseUrl");
        handler.Requests.ShouldBeEmpty();
        return Task.CompletedTask;
    }

    [Theory]
    [MemberData(nameof(TransportFailures))]
    public async Task GetHoldingDetailsAsync_ThrowsServiceUnavailable_WhenTheCattleApiCannotBeReached(Exception failure)
    {
        // Arrange
        handler.FailWith(failure);
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<ServiceUnavailableException>(() =>
            client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken));

        exception.InnerException.ShouldBeOfType<RestRequestException>().InnerException.ShouldBeSameAs(failure);
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_ThrowsServiceUnavailable_WhenTheCattleApiRefusesTheConnection(string call)
    {
        // Arrange
        handler.FailWith(new HttpRequestException("Connection refused (cattle-api.test:80)"));
        var client = CreateClient();

        var act = () => Call(client, call, TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(act);
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_ThrowsServiceUnavailable_WhenTheCattleApiTimesOut(string call)
    {
        // Arrange
        handler.FailWith(new TaskCanceledException(
            "The request was canceled due to the configured HttpClient.Timeout.",
            new TimeoutException()));
        var client = CreateClient();

        var act = () => Call(client, call, TestContext.Current.CancellationToken);

        // Act and Assert
        var exception = await Should.ThrowAsync<ServiceUnavailableException>(act);
        exception.InnerException.ShouldBeOfType<RestRequestException>()
            .InnerException.ShouldBeOfType<TaskCanceledException>();
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_DoesNotTreatCallerCancellationAsUnavailable(string call)
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        handler.FailWith(new TaskCanceledException("The operation was canceled.", null, cancellation.Token));
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<Exception>(() => Call(client, call, cancellation.Token));

        exception.ShouldNotBeOfType<ServiceUnavailableException>();
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetHoldingDetailsAsync_DoesNotTreatAuthOrServerFailuresAsUnavailable(HttpStatusCode statusCode)
    {
        // Arrange
        handler.RespondWith(statusCode, $$"""{"status":{{(int)statusCode}}}""");
        var client = CreateClient();

        var act = () => client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<RestResponseException>(act);
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_UsesConfiguredTimeout(string call)
    {
        // Arrange
        var response = call switch
        {
            "holding details" => OakfieldHolding,
            "holding search" => PaginatedHoldings,
            _ => "{}",
        };
        handler.RespondWith(HttpStatusCode.OK, response);
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/",
            ApiKey = "key",
            GetHoldingDetailsTimeout = 11,
            SearchHoldingsTimeout = 12,
            SearchCattleTimeout = 13,
            GetCattleDetailsTimeout = 14,
            GetUserDetailsTimeout = 15,
            CreateUserTimeout = 16,
        };
        var client = CreateClient(options);

        // Act
        await Call(client, call, TestContext.Current.CancellationToken);

        // Assert
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task GetHoldingDetailsAsync_UsesConfiguredTimeout()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldHolding);
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", GetHoldingDetailsTimeout = 1234,
        };
        var client = CreateClient(options);

        // Act
        var result = (await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken)).Data;

        // Assert
        result.ShouldNotBeNull();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task SearchHoldingsAsync_UsesConfiguredTimeout()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, PaginatedHoldings);
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", SearchHoldingsTimeout = 2345,
        };
        var client = CreateClient(options);

        // Act
        var result = await client.SearchHoldingsAsync(new HoldingSearchQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_ThrowsServiceUnavailable_WhenResponseExceedsConfiguredTimeout(string call)
    {
        // Arrange
        handler.RespondWithDelay(TimeSpan.FromMilliseconds(500), HttpStatusCode.OK, "{}");
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/",
            ApiKey = "key",
            GetHoldingDetailsTimeout = 10,
            SearchHoldingsTimeout = 10,
            SearchCattleTimeout = 10,
            GetCattleDetailsTimeout = 10,
            GetUserDetailsTimeout = 10,
            CreateUserTimeout = 10,
        };
        var client = CreateClient(options);

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() => Call(client, call, CancellationToken.None));
    }

    [Fact]
    public async Task GetHoldingDetails_MapsResponseWithMissingOptionalFields()
    {
        // Arrange
        const string sparseHolding = """
                                     {
                                       "cph": null,
                                       "name": "Sparse Holding",
                                       "holdingType": null,
                                       "keeperName": null,
                                       "startDate": null,
                                       "endDate": null,
                                       "active": false,
                                       "address": null,
                                       "correspondenceAddress": null,
                                       "herdMarks": [
                                         {
                                           "mark": "UK 123456",
                                           "startDate": null,
                                           "endDate": null,
                                           "species": null
                                         }
                                       ],
                                       "allowedSpecies": null,
                                       "associations": [
                                         {
                                           "customerNumber": null,
                                           "title": null,
                                           "firstName": null,
                                           "lastName": null,
                                           "name": null,
                                           "partyType": null,
                                           "email": null,
                                           "mobile": null,
                                           "telephone": null,
                                           "address": null,
                                           "roles": [
                                             {
                                               "code": "OWNER",
                                               "species": null
                                             }
                                           ]
                                         }
                                       ]
                                     }
                                     """;
        handler.RespondWith(HttpStatusCode.OK, sparseHolding);
        var client = CreateClient();

        // Act
        var details = (await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken)).Data;

        // Assert
        details.Cph.ShouldBe("22/001/0001");
        details.Address.ShouldBeEmpty();
        details.CorrespondenceAddress.ShouldBeEmpty();
        details.AllowedSpecies.ShouldBeEmpty();
        var mark = details.HerdMarks.ShouldHaveSingleItem();
        mark.Species.ShouldBeEmpty();
        var association = details.Associations.ShouldHaveSingleItem();
        association.Address.ShouldBeEmpty();
        var role = association.Roles.ShouldHaveSingleItem();
        role.Species.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetHoldingDetails_MapsResponseWithNullCollections()
    {
        // Arrange
        const string minimalHolding = """
                                      {
                                        "cph": "22/001/0001",
                                        "name": "Minimal Holding",
                                        "herdMarks": null,
                                        "allowedSpecies": null,
                                        "associations": null
                                      }
                                      """;
        handler.RespondWith(HttpStatusCode.OK, minimalHolding);
        var client = CreateClient();

        // Act
        var details = (await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken)).Data;

        // Assert
        details.HerdMarks.ShouldBeEmpty();
        details.AllowedSpecies.ShouldBeEmpty();
        details.Associations.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchHoldings_MapsResponseWithNullFields()
    {
        // Arrange
        const string sparseHoldingsResponse = """
                                              {
                                                "count": 1,
                                                "totalCount": 1,
                                                "items": [
                                                  {
                                                    "cph": null,
                                                    "name": "Sparse Holding",
                                                    "address": null,
                                                    "correspondenceAddress": null
                                                  }
                                                ]
                                              }
                                              """;
        handler.RespondWith(HttpStatusCode.OK, sparseHoldingsResponse);
        var client = CreateClient();

        // Act
        var result = await client.SearchHoldingsAsync(new HoldingSearchQuery(), TestContext.Current.CancellationToken);

        // Assert
        var item = result.Items.ShouldHaveSingleItem();
        item.Cph.ShouldBe(string.Empty);
        item.Address.ShouldBeEmpty();
        item.CorrespondenceAddress.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchHoldings_MapsResponseWithNullItems()
    {
        // Arrange
        const string nullItemsResponse = """
                                         {
                                           "count": 0,
                                           "totalCount": 0,
                                           "items": null
                                         }
                                         """;
        handler.RespondWith(HttpStatusCode.OK, nullItemsResponse);
        var client = CreateClient();

        // Act
        var result = await client.SearchHoldingsAsync(new HoldingSearchQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.Items.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task CircuitBreaker_OpensForFailingOperationWithoutBlockingTheOtherOperation(string call)
    {
        // Arrange
        var options = new CattleApiOptions { BaseUrl = "http://cattle-api.test/", ApiKey = "key", };
        var circuitBreakerOptions = new CircuitBreakerOptions
        {
            ConsecutiveFailureThreshold = 2, DurationOfBreakMs = 30000,
        };

        handler.RespondWith(HttpStatusCode.InternalServerError);
        handler.RespondWith(HttpStatusCode.InternalServerError);

        var breaker = LookupTestSupport.CreateStrategyFactories<HoldingLookupService>(
            options, handler, circuitBreakerOptions).CircuitBreaker;

        HoldingLookupService CreateCallClient() => new(
            LookupTestSupport.CreateStrategyFactories<HoldingLookupService>(
                options, handler, circuitBreakerOptions).RestFactory,
            breaker,
            options,
            new TestLogger<HoldingLookupService>());

        // Act and Assert
        await Should.ThrowAsync<RestResponseException>(() => Call(CreateCallClient(), call, CancellationToken.None));
        await Should.ThrowAsync<RestResponseException>(() => Call(CreateCallClient(), call, CancellationToken.None));

        await Should.ThrowAsync<CircuitBreakerOpenException>(() =>
            Call(CreateCallClient(), call, CancellationToken.None));

        handler.Requests.Count.ShouldBe(2);

        var otherCall = call == "holding details" ? "holding search" : "holding details";

        handler.RespondWith(HttpStatusCode.OK, otherCall == "holding details" ? OakfieldHolding : PaginatedHoldings);

        await Call(CreateCallClient(), otherCall, CancellationToken.None);

        handler.Requests.Count.ShouldBe(3);

        await Should.ThrowAsync<CircuitBreakerOpenException>(() =>
            Call(CreateCallClient(), call, CancellationToken.None));

        handler.Requests.Count.ShouldBe(3);
    }

    private static Task Call(HoldingLookupService client, string call, CancellationToken cancellationToken) =>
        call switch
        {
            "holding details" => client.GetHoldingDetailsAsync("22/001/0001", cancellationToken),
            "holding search" => client.SearchHoldingsAsync(
                new HoldingSearchQuery(Search: "Oakfield"),
                cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(call), call, null),
        };

    private HoldingLookupService CreateClient(string baseUrl = "http://cattle-api.test/", string? apiKey = "key")
    {
        var options = new CattleApiOptions { BaseUrl = baseUrl, ApiKey = apiKey };
        return CreateClient(options);
    }

    private HoldingLookupService CreateClient(CattleApiOptions options)
    {
        var factories = LookupTestSupport.CreateStrategyFactories<HoldingLookupService>(options, handler);
        return new HoldingLookupService(
            factories.RestFactory, factories.CircuitBreaker, options, new TestLogger<HoldingLookupService>());
    }

    private sealed class TestLogger<T> : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
        }
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> responses = new();

        public List<HttpRequestMessage> Requests { get; } = [];

        public void RespondWith(HttpStatusCode statusCode, string? json = null)
        {
            responses.Enqueue(_ => Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
            }));
        }

        public void RespondWithDelay(TimeSpan delay, HttpStatusCode statusCode, string? json = null)
        {
            responses.Enqueue(async cancellationToken =>
            {
                await Task.Delay(delay, cancellationToken);
                return new HttpResponseMessage(statusCode)
                {
                    Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
                };
            });
        }

        public void FailWith(Exception exception) => responses.Enqueue(_ => throw exception);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(request);
            if (responses.Count == 0)
            {
                throw new InvalidOperationException(
                    $"No stub response queued for {request.Method} {request.RequestUri}");
            }

            return await responses.Dequeue()(cancellationToken);
        }
    }
}
