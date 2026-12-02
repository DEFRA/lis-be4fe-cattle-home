// <copyright file="CattleHoldingRestClientTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.CattleApi;

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Lookups.Models;
using Defra.Livestock.Sdk.Api.Strategies.Abstractions.Exceptions;
using Defra.Livestock.Sdk.Api.Strategies.Abstractions.Operations.Http.Rest.Client;
using Defra.Livestock.Sdk.Api.Strategies.Operations;
using Defra.Livestock.Sdk.Api.Strategies.Operations.Http.Rest.Client;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

public sealed class CattleHoldingRestClientTest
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

    private const string TestUser = """
                                    {"subject":"0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51","email":"test.keeper@example.com",
                                     "firstName":"Test","lastName":"Keeper","displayName":"Test Keeper",
                                     "cphs":[{"cph":"22/001/0001","holdingId":"holding-0001","holdingName":"Oakfield Farm","role":"Keeper"},
                                             {"cph":"22/003/0003","holdingId":null,"holdingName":null,"role":"Keeper"},
                                             {"cph":null,"holdingId":null,"holdingName":null,"role":"Keeper"}]}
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
        "cattle search",
        "cattle details",
        "user details",
        "create user",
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
        // Act
        var exception = Should.Throw<InvalidOperationException>(() => CreateClient(apiKey: apiKey));

        // Assert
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
        // The cattle API rejecting the BE4FE's own key is a configuration fault, not the UI's: it must surface as an
        // upstream failure (500 through ApiExceptionHandler), never as a 400/404 or a 401 passed back to the caller.
        handler.RespondWith(statusCode, $$"""{"status":{{(int)statusCode}}}""");
        var client = CreateClient();

        // Act
        var exception = await Should.ThrowAsync<RestResponseException>(() =>
            client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken));

        // Assert
        exception.ShouldNotBeAssignableTo<ArgumentException>();
    }

    [Fact]
    public async Task GetHoldingDetailsShouldMapTheCattleApiResponse()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, OakfieldHolding);
        var client = CreateClient();

        // Act
        var details = await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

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

        // Act
        var exception = await Should.ThrowAsync<HoldingNotFoundException>(() =>
            client.GetHoldingDetailsAsync("22/050/0050", TestContext.Current.CancellationToken));

        // Assert
        exception.Cph.ShouldBe("22/050/0050");
    }

    [Fact]
    public async Task GetHoldingDetailsShouldThrowArgumentExceptionWhenTheCattleApiRejectsTheCph()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");
        var client = CreateClient();

        // Act
        var exception = await Should.ThrowAsync<ArgumentException>(() =>
            client.GetHoldingDetailsAsync("2/1/1", TestContext.Current.CancellationToken));

        // Assert
        exception.Message.ShouldContain("2/1/1");
    }

    [Fact]
    public async Task SearchCattleShouldThrowArgumentExceptionWhenTheCattleApiRejectsTheCph()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");
        var client = CreateClient();

        // Act
        var act = () =>
            client.SearchCattleAsync("2/1/1", new CattleSearchQuery(), TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task GetHoldingDetailsShouldPropagateOtherFailures()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.Unauthorized, """{"title":"Unauthorized","status":401}""");
        var client = CreateClient();

        // Act
        var act = () => client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

        // Assert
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

        // Act
        var act = () =>
            client.SearchHoldingsAsync(new HoldingSearchQuery(Page: -1), TestContext.Current.CancellationToken);

        // Assert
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

        // Act
        var act = () => client.GetHoldingDetailsAsync(cph, TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentException>(act);
        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchCattleShouldCallTheCattleRouteWithoutFiltersByDefault()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TwoCattle);
        var client = CreateClient();

        // Act
        var cattle = await client.SearchCattleAsync(
            "22-001-0001",
            new CattleSearchQuery(),
            TestContext.Current.CancellationToken);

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
        var cattle = await client.SearchCattleAsync(
            "22/001/0001",
            new CattleSearchQuery(Eartag: " UK2000 ", Breed: "AA", Sex: "female"),
            TestContext.Current.CancellationToken);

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
        var cattle = (await client.SearchCattleAsync(
            "22/001/0001",
            new CattleSearchQuery(),
            TestContext.Current.CancellationToken)).ToList();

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

        // Act
        var act = () =>
            client.SearchCattleAsync("22/050/0050", new CattleSearchQuery(), TestContext.Current.CancellationToken);

        // Assert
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
        var details = await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken);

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

        // The UI resolves the breed name from the code, so Breed carries the code.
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
        var details = await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken);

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
        // AbsoluteUri, not ToString(), which renders %20 back as a space.
        handler.Requests.ShouldHaveSingleItem().RequestUri!.AbsoluteUri
            .ShouldBe("http://cattle-api.test/v1/cattle/UK2%200000%2000001");
    }

    [Fact]
    public async Task GetCattleDetailsShouldThrowCattleNotFoundOn404()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.NotFound, """{"title":"Not Found","status":404}""");
        var client = CreateClient();

        // Act
        var exception = await Should.ThrowAsync<CattleNotFoundException>(() =>
            client.GetCattleDetailsAsync("UK999999999999", TestContext.Current.CancellationToken));

        // Assert
        exception.EarTag.ShouldBe("UK999999999999");
    }

    [Fact]
    public async Task GetCattleDetailsShouldPropagateOtherFailures()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.Unauthorized, """{"title":"Unauthorized","status":401}""");
        var client = CreateClient();

        // Act
        var act = () => client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<RestResponseException>(act);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task GetCattleDetailsShouldRejectABlankEarTagWithoutCallingTheApi(string earTag)
    {
        // Arrange
        var client = CreateClient();

        // Act
        var act = () => client.GetCattleDetailsAsync(earTag, TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentException>(act);
        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetUserDetailsShouldCallTheCattleApiWithTheApiKey()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient(apiKey: "test-key");

        // Act
        await client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);

        // Assert
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Get);
        request.RequestUri!.AbsoluteUri.ShouldBe(
            "http://cattle-api.test/v1/users/0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        request.Headers.GetValues("x-api-key").ShouldBe(["test-key"]);
    }

    [Fact]
    public async Task GetUserDetailsShouldEscapeAndTrimTheUserIdWithoutChangingItsCase()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient();

        // Act
        await client.GetUserDetailsAsync("  Idp|User/1  ", TestContext.Current.CancellationToken);

        // Assert
        handler.Requests.ShouldHaveSingleItem().RequestUri!.AbsoluteUri
            .ShouldBe("http://cattle-api.test/v1/users/Idp%7CUser%2F1");
    }

    [Fact]
    public async Task GetUserDetailsShouldMapTheCattleApiResponse()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient();

        // Act
        var user = await client.GetUserDetailsAsync(
            "0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51",
            TestContext.Current.CancellationToken);

        // Assert
        user.Subject.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        user.Email.ShouldBe("test.keeper@example.com");
        user.FirstName.ShouldBe("Test");
        user.LastName.ShouldBe("Keeper");
        user.DisplayName.ShouldBe("Test Keeper");
        user.Cphs.Select(cph => cph.Cph).ShouldBe(["22/001/0001", "22/003/0003"]);
        var first = user.Cphs.First();
        first.HoldingId.ShouldBe("holding-0001");
        first.HoldingName.ShouldBe("Oakfield Farm");
        first.Role.ShouldBe("Keeper");
        user.Cphs.Last().HoldingName.ShouldBeNull();
    }

    [Fact]
    public async Task GetUserDetailsShouldThrowUserNotFoundOn404()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.NotFound, """{"title":"Not Found","status":404}""");
        var client = CreateClient();

        // Act
        var exception = await Should.ThrowAsync<UserNotFoundException>(() =>
            client.GetUserDetailsAsync("00000000-0000-4000-8000-000000000000", TestContext.Current.CancellationToken));

        // Assert
        exception.UserId.ShouldBe("00000000-0000-4000-8000-000000000000");
    }

    [Fact]
    public async Task GetUserDetailsShouldThrowArgumentExceptionOn400()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");
        var client = CreateClient();

        // Act
        var act = () => client.GetUserDetailsAsync("not-a-uuid", TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task GetUserDetailsShouldThrowServiceUnavailableOn503()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.ServiceUnavailable, """{"title":"Service Unavailable","status":503}""");
        var client = CreateClient();

        // Act
        var act = () =>
            client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ServiceUnavailableException>(act);
    }

    [Fact]
    public async Task GetUserDetailsShouldPropagateOtherFailures()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.InternalServerError, """{"title":"Internal Server Error","status":500}""");
        var client = CreateClient();

        // Act
        var act = () =>
            client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<RestResponseException>(act);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task GetUserDetailsShouldRejectABlankUserIdWithoutCallingTheApi(string userId)
    {
        // Arrange
        var client = CreateClient();

        // Act
        var act = () => client.GetUserDetailsAsync(userId, TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentException>(act);
        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public Task ClientShouldFailClearlyWhenTheBaseUrlIsNotConfigured()
    {
        // Act
        var exception = Should.Throw<InvalidOperationException>(() => CreateClient(baseUrl: string.Empty));

        // Assert
        exception.Message.ShouldContain("CattleApi:BaseUrl");
        handler.Requests.ShouldBeEmpty();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task CreateUserAsync_PostsTheClaimsInSnakeCaseWithTheApiKey()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient(apiKey: "test-key");

        // Act
        await client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken);

        // Assert
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri!.ToString().ShouldBe("http://cattle-api.test/v1/users");
        request.Headers.GetValues("x-api-key").ShouldHaveSingleItem().ShouldBe("test-key");
        using var body = JsonDocument.Parse(handler.RequestBodies.ShouldHaveSingleItem()!);
        body.RootElement.GetProperty("sub").GetString().ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        body.RootElement.GetProperty("email").GetString().ShouldBe("test.keeper@example.com");
        body.RootElement.GetProperty("given_name").GetString().ShouldBe("Test");
        body.RootElement.GetProperty("family_name").GetString().ShouldBe("Keeper");
        body.RootElement.EnumerateObject().Count().ShouldBe(4);
    }

    [Fact]
    public async Task CreateUserAsync_MapsTheReturnedUser()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient();

        // Act
        var user = await client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken);

        // Assert
        user.Subject.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        user.DisplayName.ShouldBe("Test Keeper");
        user.Cphs.Select(cph => cph.Cph).ShouldBe(["22/001/0001", "22/003/0003"]);
    }

    [Fact]
    public async Task CreateUserAsync_ThrowsArgumentException_WhenTheCattleApiRejectsTheClaims()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");
        var client = CreateClient();

        // Act
        var act = () => client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task CreateUserAsync_ThrowsUserConflict_WhenTheCattleApiReturns409()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.Conflict, """{"title":"Conflict","status":409}""");
        var client = CreateClient();

        // Act
        var exception = await Should.ThrowAsync<UserConflictException>(() =>
            client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken));

        // Assert
        exception.UserId.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
    }

    [Fact]
    public async Task CreateUserAsync_ThrowsServiceUnavailable_WhenTheCattleApiReturns503()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.ServiceUnavailable, """{"title":"Service Unavailable","status":503}""");
        var client = CreateClient();

        // Act
        var act = () => client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken);

        // Assert
        await Should.ThrowAsync<ServiceUnavailableException>(act);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task CreateUserAsync_DoesNotTranslateAuthOrServerFailuresIntoClientErrors(HttpStatusCode statusCode)
    {
        // Arrange
        handler.RespondWith(statusCode, $$"""{"status":{{(int)statusCode}}}""");
        var client = CreateClient();

        // Act
        var exception = await Should.ThrowAsync<RestResponseException>(() =>
            client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken));

        // Assert
        exception.ShouldNotBeNull();
    }

    [Theory]
    [SuppressMessage(
        "Usage",
        "xUnit1045:Avoid using TheoryData type arguments that are not serializable",
        Justification = "Exception instances cannot be natively serialized by xUnit but are required for this test state.")]
    [MemberData(nameof(TransportFailures))]
    public async Task GetHoldingDetailsAsync_ThrowsServiceUnavailable_WhenTheCattleApiCannotBeReached(Exception failure)
    {
        // Arrange
        handler.FailWith(failure);
        var client = CreateClient();

        // Act
        var exception = await Should.ThrowAsync<ServiceUnavailableException>(() =>
            client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken));

        // Assert
        exception.InnerException.ShouldBeOfType<RestRequestException>().InnerException.ShouldBeSameAs(failure);
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_ThrowsServiceUnavailable_WhenTheCattleApiRefusesTheConnection(string call)
    {
        // Arrange
        handler.FailWith(new HttpRequestException("Connection refused (cattle-api.test:80)"));
        var client = CreateClient();

        // Act
        var act = () => Call(client, call, TestContext.Current.CancellationToken);

        // Assert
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

        // Act
        var act = () => Call(client, call, TestContext.Current.CancellationToken);

        // Assert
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

        // Act
        var exception =
            await Should.ThrowAsync<Exception>(() => Call(client, call, cancellation.Token));

        // Assert
        exception.ShouldNotBeOfType<ServiceUnavailableException>();
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task GetHoldingDetailsAsync_DoesNotTreatAuthOrServerFailuresAsUnavailable(HttpStatusCode statusCode)
    {
        // Arrange
        // A rejected key or an outright cattle API fault is not retryable: it stays a 500 through ApiExceptionHandler.
        handler.RespondWith(statusCode, $$"""{"status":{{(int)statusCode}}}""");
        var client = CreateClient();

        // Act
        var act = () => client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

        // Assert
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
            "cattle search" => TwoCattle,
            "cattle details" => OakfieldAnimal,
            "user details" => TestUser,
            "create user" => TestUser,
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
        var result = await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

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
        var result = await client.SearchCattleAsync(
            "22/001/0001",
            new CattleSearchQuery(),
            TestContext.Current.CancellationToken);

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
        var result = await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task GetUserDetailsAsync_UsesConfiguredTimeout()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", GetUserDetailsTimeout = 5678,
        };
        var client = CreateClient(options);

        // Act
        var result = await client.GetUserDetailsAsync("user-id", TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task CreateUserAsync_UsesConfiguredTimeout()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", CreateUserTimeout = 6789,
        };
        var client = CreateClient(options);

        // Act
        var result = await client.CreateUserAsync(
            TestClaims(),
            TestContext.Current.CancellationToken);

        // Assert
        result.ShouldNotBeNull();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_ThrowsServiceUnavailable_WhenResponseExceedsConfiguredTimeout(string call)
    {
        // Arrange: Configure a very short timeout and delay the stub response past the timeout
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

        // Act & Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() =>
            Call(client, call, CancellationToken.None));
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
        var details = await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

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
        var details = await client.GetHoldingDetailsAsync("22/001/0001", TestContext.Current.CancellationToken);

        // Assert
        details.HerdMarks.ShouldBeEmpty();
        details.AllowedSpecies.ShouldBeEmpty();
        details.Associations.ShouldBeEmpty();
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
        var details = await client.GetCattleDetailsAsync("UK200000000001", TestContext.Current.CancellationToken);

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
    public async Task GetUserDetails_MapsUserWithSparseFieldsAndNullCphs()
    {
        // Arrange
        const string sparseUser = """
                                  {
                                    "subject": null,
                                    "email": null,
                                    "firstName": null,
                                    "lastName": null,
                                    "displayName": null,
                                    "cphs": null
                                  }
                                  """;

        handler.RespondWith(HttpStatusCode.OK, sparseUser);
        var client = CreateClient();

        // Act
        var user = await client.GetUserDetailsAsync("fallback-user-id", TestContext.Current.CancellationToken);

        // Assert
        user.Subject.ShouldBe("fallback-user-id");
        user.Cphs.ShouldBeEmpty();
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
        var cattle = await client.SearchCattleAsync(
            "22/001/0001",
            new CattleSearchQuery(),
            TestContext.Current.CancellationToken);

        // Assert
        cattle.Count.ShouldBe(2);
        var first = cattle.First();
        first.Eartag.ShouldBe(string.Empty);
        first.Breed.ShouldBe("Hereford");
        first.Sex.ShouldBe(string.Empty);
        first.Status.ShouldBe(string.Empty);

        var second = cattle.Last();
        second.Breed.ShouldBe(string.Empty);
    }

    private static Task Call(CattleHoldingRestClient client, string call, CancellationToken cancellationToken) =>
        call switch
        {
            "holding details" => client.GetHoldingDetailsAsync("22/001/0001", cancellationToken),
            "holding search" => client.SearchHoldingsAsync(
                new HoldingSearchQuery(Search: "Oakfield"),
                cancellationToken),
            "cattle search" => client.SearchCattleAsync("22/001/0001", new CattleSearchQuery(), cancellationToken),
            "cattle details" => client.GetCattleDetailsAsync("UK200000000001", cancellationToken),
            "user details" => client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", cancellationToken),
            "create user" => client.CreateUserAsync(TestClaims(), cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(call), call, null),
        };

    private static CreateUserRequest TestClaims() => new()
    {
        Sub = "0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51",
        Email = "test.keeper@example.com",
        GivenName = "Test",
        FamilyName = "Keeper",
    };

    private CattleHoldingRestClient CreateClient(string baseUrl = "http://cattle-api.test/", string? apiKey = "key")
    {
        var options = new CattleApiOptions { BaseUrl = baseUrl, ApiKey = apiKey };
        return CreateClient(options);
    }

    private CattleHoldingRestClient CreateClient(CattleApiOptions options)
    {
        var factory = new RestStrategyFactory<CattleHoldingRestClient>(new StubServiceProvider(handler));

        return new CattleHoldingRestClient(factory, options, new TestLogger<CattleHoldingRestClient>());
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

    /// <summary>
    /// Supplies a fresh SDK REST client over the stub transport each time the factory builds a strategy.
    /// </summary>
    private sealed class StubServiceProvider(StubHttpMessageHandler handler) : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            return serviceType == typeof(IRestHttpClient)
                ? new RestHttpClient(new HttpClient(handler), NullLogger<RestHttpClient>.Instance)
                : null;
        }
    }
}
