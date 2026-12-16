// <copyright file="CphsEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Endpoints.Cphs;

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;

public class CphsEndpointsTest : LookupTestSupport
{
    [Fact]
    public async Task GetCattleForCphShouldReturnCattleFromProvider()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/cphs/12/345/6789/cattle", TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<CachedLookupResponse<List<CattleSummary>>>(
            SerializerOptions,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        payload.ShouldNotBeNull();
        payload.Source.ShouldBe("cattle-api");
        payload.CachedUntilUtc.ShouldBeNull();
        payload.Data.Count.ShouldBe(2);
        payload.Data[0].BreedCode.ShouldBe("AA");
        payload.Data[0].DateOnCph.ShouldBe(new DateOnly(2024, 2, 1));
        factory.HoldingClient.LastCph.ShouldBe("12/345/6789");
        factory.HoldingClient.LastQuery.ShouldNotBeNull().IsEmpty.ShouldBeTrue();
    }

    [Fact]
    public async Task GetCattleForCphShouldPassSearchFiltersToTheCattleApi()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/cphs/12/345/6789/cattle?eartag=UK123&breed=Angus&sex=Female", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var query = factory.HoldingClient.LastQuery.ShouldNotBeNull();
        query.Eartag.ShouldBe("UK123");
        query.Breed.ShouldBe("Angus");
        query.Sex.ShouldBe("Female");
    }

    [Fact]
    public async Task GetHoldingDetailsShouldReturnDetailsFromTheCattleApi()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/cphs/12/345/6789", TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<CachedLookupResponse<HoldingDetailed>>(
            SerializerOptions,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        payload.ShouldNotBeNull();
        payload.Source.ShouldBe("cattle-api");
        payload.Data.Cph.ShouldBe("12/345/6789");
        payload.Data.Name.ShouldBe("Test Farm");
        payload.Data.KeeperName.ShouldBe("Test Keeper");
        payload.Data.StartDate.ShouldBe(DateTimeOffset.Parse("2020-01-01T00:00:00+00:00", CultureInfo.InvariantCulture));
        payload.Data.EndDate.ShouldBeNull();
        payload.Data.Active.ShouldBe(true);
        var mark = payload.Data.HerdMarks.ShouldHaveSingleItem();
        mark.Mark.ShouldBe("UK 123456");
        mark.Species.ShouldBe(["Cattle"]);
        var assoc = payload.Data.Associations.ShouldHaveSingleItem();
        assoc.CustomerNumber.ShouldBe("CN123");
        assoc.Name.ShouldBe("Test Keeper");
        assoc.Roles.ShouldHaveSingleItem().Code.ShouldBe("KEEPER");
    }

    [Fact]
    public async Task GetHoldingDetailsShouldReturnProblemDetailsWhenTheHoldingIsUnknown()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/cphs/99/999/9999", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldContain("99/999/9999");
    }

    [Fact]
    public async Task SearchHoldingsShouldReturnPaginatedHoldingsWithSearchPagingAndSortingParameters()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/cphs?search=oakfield&page=2&pageSize=20&sort=name&order=desc", TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<PaginatedResponse<Holding>>(
            SerializerOptions,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        payload.ShouldNotBeNull();
        payload.Count.ShouldBe(1);
        payload.TotalCount.ShouldBe(1);
        payload.Page.ShouldBe(2);
        payload.PageSize.ShouldBe(20);
        var holding = payload.Items.ShouldHaveSingleItem();
        holding.Cph.ShouldBe("22/001/0001");
        holding.Name.ShouldBe("Oakfield Farm");
        holding.HoldingType.ShouldBe("AH");
        holding.KeeperName.ShouldBe("Oakfield Farmer");
        holding.StartDate.ShouldBe(DateTimeOffset.Parse("2020-01-01T00:00:00+00:00", CultureInfo.InvariantCulture));
        holding.EndDate.ShouldBeNull();
        holding.Active.ShouldBe(true);

        factory.HoldingClient.LastHoldingQuery.ShouldNotBeNull();
        factory.HoldingClient.LastHoldingQuery.Search.ShouldBe("oakfield");
        factory.HoldingClient.LastHoldingQuery.Page.ShouldBe(2);
        factory.HoldingClient.LastHoldingQuery.PageSize.ShouldBe(20);
        factory.HoldingClient.LastHoldingQuery.Sort.ShouldBe("name");
        factory.HoldingClient.LastHoldingQuery.Order.ShouldBe("desc");
    }

    [Fact]
    public async Task SearchHoldingsShouldWriteResponseInSnakeCase()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var body = await client.GetStringAsync("/api/cphs?search=oakfield", TestContext.Current.CancellationToken);

        // Assert
        body.ShouldContain("\"total_count\":1");
        body.ShouldContain("\"has_next_page\":false");
        body.ShouldContain("\"holding_type\":\"AH\"");
        body.ShouldContain("\"keeper_name\":\"Oakfield Farmer\"");
        body.ShouldContain("\"active\":true");
    }

    [Fact]
    public async Task SearchHoldingsShouldReturnProblemDetails400WhenRejectedByCattleApi()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/cphs?search=invalid", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
