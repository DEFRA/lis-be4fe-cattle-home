// <copyright file="CattleEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Endpoints.Cattle;

using System.Net;
using System.Net.Http.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;

public class CattleEndpointsTest : LookupTestSupport
{
    [Fact]
    public async Task GetCattleDetailsShouldReturnDetailsFromTheCattleApi()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/cattle/uk200000000001", TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<CachedLookupResponse<CattleDetails>>(
            SerializerOptions,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        payload.ShouldNotBeNull();
        payload.Source.ShouldBe("cattle-api");
        payload.Data.CattleId.ShouldBe("UK200000000001");
        payload.Data.Breed.ShouldBe("AA");
        payload.Data.State.ShouldBe("Alive");
        payload.Data.RestrictionStatus.ShouldBe("None");
        payload.Data.DateRegistered.ShouldBe(new DateOnly(2021, 2, 7));
        payload.Data.DamType.ShouldBe("genetic");
        payload.Data.GeneticDamTag.ShouldBe("UK200000000098");
        payload.Data.Cph.ShouldBeNull();
        payload.Data.CurrentLocation.ShouldNotBeNull();
        payload.Data.CurrentLocation.Identifier.ShouldBe("22/001/0001");
        payload.Data.CurrentLocation.Name.ShouldBe("Oakfield Farm");
        payload.Data.RegisteredLocation.ShouldNotBeNull();
        payload.Data.RegisteredLocation.Identifier.ShouldBe("22/002/0002");
        payload.Data.RegisteredLocation.Name.ShouldBe("Birth Farm");
        payload.Data.DeathLocation.ShouldBeNull();
        factory.HoldingClient.LastEarTag.ShouldBe("UK200000000001");
    }

    [Fact]
    public async Task GetCattleDetailsShouldWriteTheResponseInSnakeCase()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var body = await client.GetStringAsync("/api/cattle/uk200000000001", TestContext.Current.CancellationToken);

        // Assert
        body.ShouldContain("\"cattle_id\":\"uk200000000001\"");
        body.ShouldContain("\"current_location\":{");
        body.ShouldContain("\"full_identifier\":\"22/001/0001/sub1\"");
        body.ShouldContain("\"premises_type\":\"Agricultural\"");
    }

    [Fact]
    public async Task GetCattleDetailsShouldServeTheSecondCallFromTheCache()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        await client.GetAsync("/api/cattle/UK200000000001", TestContext.Current.CancellationToken);

        // Act
        var second = await client.GetFromJsonAsync<CachedLookupResponse<CattleDetails>>(
            "/api/cattle/UK200000000001",
            SerializerOptions,
            TestContext.Current.CancellationToken);

        // Assert
        second.ShouldNotBeNull();
        second.Source.ShouldBe("cache");
        factory.HoldingClient.CattleDetailCallCount.ShouldBe(1);
    }

    [Fact]
    public async Task GetCattleDetailsShouldReturnProblemDetails404WhenTheAnimalIsUnknown()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/cattle/UNKNOWN-TAG", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldContain("UNKNOWN-TAG");
    }
}
