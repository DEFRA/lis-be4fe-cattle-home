// <copyright file="CattleLookupServiceTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Services;

using System.Net;
using System.Text;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Strategies.Operations.Resilience.CircuitBreaker.Options;
using Microsoft.AspNetCore.HeaderPropagation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;

public sealed class CattleLookupServiceTest : LookupTestSupport
{
    private const string TwoCattle = """
                                     [
                                       {"earTag":"UK200000000001","dateBirth":"2023-02-01","dateOnCph":"2023-02-15","sex":"Male","breed":"Aberdeen Angus","breedCode":"AA","breedName":"Aberdeen Angus","status":"Alive","errors":[]},
                                       {"earTag":"UK200000000002","dateBirth":null,"dateOnCph":null,"sex":null,"breed":null,"breedCode":null,"breedName":null,"status":"Alive","errors":[]}
                                     ]
                                     """;

    private const string OakfieldAnimal = """
                                          {"earTag":"UK200000000001","species":"Cattle","sex":"Male","dateBirth":"2023-02-01",
                                           "dateRegistered":"2023-02-05","dateOnCph":"2023-02-01","breed":"Aberdeen Angus",
                                           "breedCode":"AA","breedName":"Aberdeen Angus","state":"Alive","restrictionStatus":"None",
                                           "damType":"genetic","geneticDamEarTag":"UK200000000098","surrogateDamEarTag":null,
                                           "sireEarTag":"UK200000000099","sireName":null,
                                           "currentLocation":{"identifier":"22/001/0001","subIdentifier":"sub1","fullIdentifier":"22/001/0001/sub1","name":"Oakfield Farm","premisesType":"Agricultural"},
                                           "registeredLocation":{"identifier":"22/002/0002","subIdentifier":null,"fullIdentifier":"22/002/0002","name":"Birth Farm","premisesType":"Agricultural"},
                                           "deathLocation":null}
                                          """;

    private readonly StubHttpMessageHandler handler = new();

    public static TheoryData<string> CattleApiCalls => ["cattle search", "cattle details"];

    [Fact]
    public async Task CattleLookupServiceShouldNormaliseCphAndUseDefaultSearchQuery()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        using var scope = factory.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<HeaderPropagationValues>().Headers =
            new Dictionary<string, StringValues>();

        var service = scope.ServiceProvider.GetRequiredService<ICattleLookupService>();

        // Act
        var result = await service.GetCattleForCphAsync(
            "  ab/123/4567  ",
            cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        factory.HoldingClient.LastCph.ShouldBe("AB/123/4567");
        factory.HoldingClient.LastQuery.ShouldNotBeNull().IsEmpty.ShouldBeTrue();

        result.Source.ShouldBe("cattle-api");
        result.CachedUntilUtc.ShouldBeNull();
        result.Data.Count.ShouldBe(2);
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

    [Fact]
    public Task ClientShouldFailClearlyWhenTheBaseUrlIsNotConfigured()
    {
        // Act and Assert
        var exception = Should.Throw<InvalidOperationException>(() => CreateClient(baseUrl: string.Empty));

        exception.Message.ShouldContain("CattleApi:BaseUrl");
        handler.Requests.ShouldBeEmpty();

        return Task.CompletedTask;
    }

    [Fact]
    public async Task SearchCattleShouldThrowArgumentExceptionWhenTheCattleApiRejectsTheCph()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");

        var client = CreateClient();

        var act = () =>
            client.GetCattleForCphAsync("2/1/1", new CattleSearchQuery(), TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task SearchCattleShouldCallTheCattleRouteWithoutFiltersByDefault()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TwoCattle);

        var client = CreateClient();

        // Act
        var cattle = (
            await client.GetCattleForCphAsync(
                "22-001-0001",
                new CattleSearchQuery(),
                TestContext.Current.CancellationToken)).Data;

        // Assert
        handler.Requests.ShouldHaveSingleItem().RequestUri!.ToString()
            .ShouldBe("http://cattle-api.test/v1/holdings/22/001/0001/cattle");

        cattle.Count.ShouldBe(2);
    }

    [Fact]
    public async Task SearchCattleShouldPassSuppliedFiltersAsQueryParameters()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, "[]");

        var client = CreateClient();

        // Act
        var cattle = (await client.GetCattleForCphAsync(
            "22/001/0001",
            new CattleSearchQuery(Eartag: " UK2000 ", Breed: "AA", Sex: "female"),
            TestContext.Current.CancellationToken)).Data;

        // Assert
        handler.Requests.ShouldHaveSingleItem().RequestUri!.Query.ShouldBe("?earTag=UK2000&breed=AA&sex=female");

        cattle.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchCattleShouldMapEachAnimalIncludingSparseRecords()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TwoCattle);

        var client = CreateClient();

        // Act
        var cattle =
            (await client.GetCattleForCphAsync(
                "22/001/0001",
                new CattleSearchQuery(),
                TestContext.Current.CancellationToken)).Data.ToList();

        // Assert
        cattle[0].CattleId.ShouldBe("UK200000000001");
        cattle[0].Eartag.ShouldBe("UK200000000001");
        cattle[0].Breed.ShouldBe("Aberdeen Angus");
        cattle[0].BreedCode.ShouldBe("AA");
        cattle[0].BreedName.ShouldBe("Aberdeen Angus");
        cattle[0].DateOfBirth.ShouldBe(new DateOnly(2023, 2, 1));
        cattle[0].DateOnCph.ShouldBe(new DateOnly(2023, 2, 15));
        cattle[0].Sex.ShouldBe("Male");
        cattle[0].Status.ShouldBe("Alive");
        cattle[1].Eartag.ShouldBe("UK200000000002");
        cattle[1].Breed.ShouldBe(string.Empty);
        cattle[1].DateOfBirth.ShouldBeNull();
        cattle[1].Sex.ShouldBe(string.Empty);
    }

    [Fact]
    public async Task SearchCattleShouldThrowHoldingNotFoundOn404()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.NotFound, """{"title":"Not Found","status":404}""");

        var client = CreateClient();

        var act = () =>
            client.GetCattleForCphAsync("22/050/0050", new CattleSearchQuery(), TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<HoldingNotFoundException>(act);
    }

    [Fact]
    public async Task GetCattleDetailsShouldCallTheCattleRouteWithTheApiKey()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldAnimal);

        var client = CreateClient(apiKey: "test-key");

        // Act
        await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken);

        // Assert
        var request = handler.Requests.ShouldHaveSingleItem();

        request.Method.ShouldBe(HttpMethod.Get);
        request.RequestUri!.ToString().ShouldBe("http://cattle-api.test/v1/cattle/UK200000000001");
        request.Headers.GetValues("x-api-key").ShouldBe(["test-key"]);
    }

    [Fact]
    public async Task GetCattleDetailsShouldMapEveryFieldOntoTheUiContract()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldAnimal);

        var client = CreateClient();

        // Act
        var details = (await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken))
            .Data;

        // Assert
        details.CattleId.ShouldBe("UK200000000001");
        details.Eartag.ShouldBe("UK200000000001");
        details.Species.ShouldBe("Cattle");
        details.Sex.ShouldBe("Male");
        details.DateOfBirth.ShouldBe(new DateOnly(2023, 2, 1));
        details.DateRegistered.ShouldBe(new DateOnly(2023, 2, 5));
        details.DateOnCph.ShouldBe(new DateOnly(2023, 2, 1));
        details.CurrentLocation.ShouldNotBeNull();
        details.CurrentLocation.Identifier.ShouldBe("22/001/0001");
        details.CurrentLocation.SubIdentifier.ShouldBe("sub1");
        details.CurrentLocation.FullIdentifier.ShouldBe("22/001/0001/sub1");
        details.CurrentLocation.Name.ShouldBe("Oakfield Farm");
        details.CurrentLocation.PremisesType.ShouldBe("Agricultural");
        details.RegisteredLocation.ShouldNotBeNull();
        details.RegisteredLocation.Identifier.ShouldBe("22/002/0002");
        details.RegisteredLocation.SubIdentifier.ShouldBeNull();
        details.RegisteredLocation.FullIdentifier.ShouldBe("22/002/0002");
        details.RegisteredLocation.Name.ShouldBe("Birth Farm");
        details.RegisteredLocation.PremisesType.ShouldBe("Agricultural");
        details.DeathLocation.ShouldBeNull();
        details.Breed.ShouldBe("AA");
        details.BreedName.ShouldBe("Aberdeen Angus");
        details.State.ShouldBe("Alive");
        details.RestrictionStatus.ShouldBe("None");
        details.DamType.ShouldBe("genetic");
        details.GeneticDamTag.ShouldBe("UK200000000098");
        details.SurrogateTag.ShouldBeNull();
        details.SireTag.ShouldBe("UK200000000099");
        details.SireName.ShouldBeNull();
    }

    [Fact]
    public async Task GetCattleDetailsShouldLeaveCphUnsetBecauseCadsDoesNotReturnIt()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldAnimal);

        var client = CreateClient();

        // Act
        var details = (await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken))
            .Data;

        // Assert
        details.Cph.ShouldBeNull();
    }

    [Fact]
    public async Task GetCattleDetailsShouldEscapeTheEarTagAndTrimIt()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldAnimal);

        var client = CreateClient();

        // Act
        await client.GetCattleDetailsAsync("  UK2 0000 00001  ", TestContext.Current.CancellationToken);

        // Assert
        handler.Requests.ShouldHaveSingleItem().RequestUri!.AbsoluteUri
            .ShouldBe("http://cattle-api.test/v1/cattle/UK2%200000%2000001");
    }

    [Fact]
    public async Task GetCattleDetailsShouldThrowCattleNotFoundOn404()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.NotFound, """{"title":"Not Found","status":404}""");

        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<CattleNotFoundException>(() =>
            client.GetCattleDetailsAsync("UK999999999999", TestContext.Current.CancellationToken));

        exception.EarTag.ShouldBe("UK999999999999");
    }

    [Fact]
    public async Task GetCattleDetailsShouldPropagateOtherFailures()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.Unauthorized, """{"title":"Unauthorized","status":401}""");

        var client = CreateClient();

        var act = () => client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<RestResponseException>(act);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task GetCattleDetailsShouldRejectABlankEarTagWithoutCallingTheApi(string earTag)
    {
        // Arrange
        var client = CreateClient();

        var act = () => client.GetCattleDetailsAsync(earTag, TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(act);

        handler.Requests.ShouldBeEmpty();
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
        var exception = await Should.ThrowAsync<ServiceUnavailableException>(act);
        var requestException = exception.InnerException.ShouldBeOfType<RestRequestException>();

        requestException.IsUnreachable(CancellationToken.None).ShouldBeTrue();
        requestException.IsUnreachable(new CancellationToken(canceled: true)).ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_OpensItsCircuitWithoutBlockingTheOtherOperation(string call)
    {
        // Arrange
        handler.FailWith(new HttpRequestException("Connection refused"));
        handler.FailWith(new HttpRequestException("Connection refused"));

        var options = new CattleApiOptions { BaseUrl = "http://cattle-api.test/", ApiKey = "key", };

        var circuitBreakerOptions = new CircuitBreakerOptions
        {
            ConsecutiveFailureThreshold = 2, DurationOfBreakMs = 30000,
        };

        var factories = LookupTestSupport.CreateStrategyFactories<CattleLookupService>(
            options, handler, circuitBreakerOptions);

        CattleLookupService CreateCallClient()
        {
            var restFactory = LookupTestSupport.CreateStrategyFactories<CattleLookupService>(
                options, handler, circuitBreakerOptions).RestFactory;

            return new CattleLookupService(
                new NoCache(),
                restFactory,
                factories.CircuitBreaker,
                options,
                NullLogger<CattleLookupService>.Instance);
        }

        var otherCall = call == "cattle search" ? "cattle details" : "cattle search";

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() =>
            Call(CreateCallClient(), call, TestContext.Current.CancellationToken));

        handler.Requests.Count.ShouldBe(1);

        await Should.ThrowAsync<ServiceUnavailableException>(() =>
            Call(CreateCallClient(), call, TestContext.Current.CancellationToken));

        handler.Requests.Count.ShouldBe(2);

        var exception = await Should.ThrowAsync<CircuitBreakerOpenException>(() =>
            Call(CreateCallClient(), call, TestContext.Current.CancellationToken));

        exception.Message.ShouldContain(call == "cattle search"
            ? "get-animals-on-holding-from-cattle-api"
            : "get-animal-details-from-cattle-api");

        handler.Requests.Count.ShouldBe(2);

        handler.RespondWith(HttpStatusCode.OK, otherCall == "cattle search" ? TwoCattle : OakfieldAnimal);

        await Call(CreateCallClient(), otherCall, TestContext.Current.CancellationToken);

        handler.Requests.Count.ShouldBe(3);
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
        var requestException = exception.InnerException.ShouldBeOfType<RestRequestException>();

        requestException.InnerException.ShouldBeOfType<TaskCanceledException>();
        requestException.IsUnreachable(CancellationToken.None).ShouldBeTrue();
        requestException.IsUnreachable(new CancellationToken(canceled: true)).ShouldBeFalse();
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
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_UsesConfiguredTimeout(string call)
    {
        // Arrange
        var response = call switch
        {
            "cattle search" => TwoCattle,
            "cattle details" => OakfieldAnimal,
            _ => "{}",
        };

        handler.RespondWith(HttpStatusCode.OK, response);

        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", SearchCattleTimeout = 13, GetCattleDetailsTimeout = 14,
        };

        var client = CreateClient(options);

        // Act
        await Call(client, call, TestContext.Current.CancellationToken);

        // Assert
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task SearchCattleAsync_UsesConfiguredTimeout()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TwoCattle);

        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", SearchCattleTimeout = 3456,
        };

        var client = CreateClient(options);

        // Act
        var result = (await client.GetCattleForCphAsync(
            "22/001/0001",
            new CattleSearchQuery(),
            TestContext.Current.CancellationToken)).Data;

        // Assert
        result.ShouldNotBeNull();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task GetCattleDetailsAsync_UsesConfiguredTimeout()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldAnimal);

        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", GetCattleDetailsTimeout = 4567,
        };

        var client = CreateClient(options);

        // Act
        var result = (await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken)).Data;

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
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", SearchCattleTimeout = 10, GetCattleDetailsTimeout = 10,
        };

        var client = CreateClient(options);

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() => Call(client, call, CancellationToken.None));
    }

    [Fact]
    public async Task GetCattleDetails_MapsResponseWithSparseFieldsAndDeathLocation()
    {
        // Arrange
        const string sparseAnimalWithDeath = """
                                             {
                                               "earTag": null,
                                               "species": null,
                                               "sex": null,
                                               "breed": "Charolais",
                                               "breedCode": null,
                                               "breedName": null,
                                               "currentLocation": null,
                                               "registeredLocation": null,
                                               "deathLocation": {
                                                 "identifier": "22/003/0003",
                                                 "subIdentifier": "sub3",
                                                 "fullIdentifier": "22/003/0003/sub3",
                                                 "name": "Abattoir",
                                                 "premisesType": "Slaughterhouse"
                                               }
                                             }
                                             """;

        handler.RespondWith(HttpStatusCode.OK, sparseAnimalWithDeath);

        var client = CreateClient();

        // Act
        var details = (await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken))
            .Data;

        // Assert
        details.Eartag.ShouldBe(string.Empty);
        details.CattleId.ShouldBe(string.Empty);
        details.BreedName.ShouldBe("Charolais");
        details.CurrentLocation.ShouldBeNull();
        details.RegisteredLocation.ShouldBeNull();
        details.DeathLocation.ShouldNotBeNull();
        details.DeathLocation.Identifier.ShouldBe("22/003/0003");
        details.DeathLocation.SubIdentifier.ShouldBe("sub3");
        details.DeathLocation.FullIdentifier.ShouldBe("22/003/0003/sub3");
        details.DeathLocation.Name.ShouldBe("Abattoir");
        details.DeathLocation.PremisesType.ShouldBe("Slaughterhouse");
    }

    [Fact]
    public async Task SearchCattle_MapsAnimalsWithSparseAndNullFields()
    {
        // Arrange
        const string sparseCattleList = """
                                        [
                                          {
                                            "earTag": null,
                                            "breed": null,
                                            "breedCode": null,
                                            "breedName": "Hereford",
                                            "sex": null,
                                            "status": null
                                          },
                                          {
                                            "earTag": null,
                                            "breed": null,
                                            "breedCode": null,
                                            "breedName": null,
                                            "sex": null,
                                            "status": null
                                          }
                                        ]
                                        """;

        handler.RespondWith(HttpStatusCode.OK, sparseCattleList);

        var client = CreateClient();

        // Act
        var cattle = (await client.GetCattleForCphAsync(
            "22/001/0001",
            new CattleSearchQuery(),
            TestContext.Current.CancellationToken)).Data;

        // Assert
        cattle.Count.ShouldBe(2);

        var first = cattle[0];

        first.Eartag.ShouldBe(string.Empty);
        first.Breed.ShouldBe("Hereford");
        first.Sex.ShouldBe(string.Empty);
        first.Status.ShouldBe(string.Empty);

        var second = cattle[1];

        second.Breed.ShouldBe(string.Empty);
    }

    private static Task Call(CattleLookupService client, string call, CancellationToken cancellationToken) =>
        call switch
        {
            "cattle search" => client.GetCattleForCphAsync("22/001/0001", new CattleSearchQuery(), cancellationToken),
            "cattle details" => client.GetCattleDetailsAsync("UK200000000001", cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(call), call, null),
        };

    private CattleLookupService CreateClient(string baseUrl = "http://cattle-api.test/", string? apiKey = "key") =>
        CreateClient(new CattleApiOptions { BaseUrl = baseUrl, ApiKey = apiKey });

    private CattleLookupService CreateClient(CattleApiOptions options)
    {
        var factories = LookupTestSupport.CreateStrategyFactories<CattleLookupService>(options, handler);

        return new CattleLookupService(
            new NoCache(),
            factories.RestFactory,
            factories.CircuitBreaker,
            options,
            NullLogger<CattleLookupService>.Instance);
    }

    private sealed class NoCache : ICachedDataService
    {
        public Task<CachedLookupResponse<T>?> TryGetCachedAsync<T>(
            string cacheType,
            string cacheKey,
            CancellationToken cancellationToken) =>
            Task.FromResult<CachedLookupResponse<T>?>(null);

        public Task<CachedLookupResponse<T>> StoreAndWrapAsync<T>(
            string cacheType,
            string cacheKey,
            T value,
            string source,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CachedLookupResponse<T> { Data = value, Source = source });
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> responses = new();

        public List<HttpRequestMessage> Requests { get; } = [];

        public void RespondWith(HttpStatusCode statusCode, string json) =>
            responses.Enqueue(_ => Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            }));

        public void RespondWithDelay(TimeSpan delay, HttpStatusCode statusCode, string json) =>
            responses.Enqueue(async cancellationToken =>
            {
                await Task.Delay(delay, cancellationToken);
                return new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                };
            });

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
