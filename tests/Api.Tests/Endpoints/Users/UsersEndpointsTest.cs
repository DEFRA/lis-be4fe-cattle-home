// <copyright file="UsersEndpointsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Endpoints.Users;

using System.Net;
using System.Net.Http.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;

public class UsersEndpointsTest : LookupTestSupport
{
    [Fact]
    public async Task GetCphsForUserShouldReturnTheUsersCphsFromTheCattleApiWithoutCaching()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        await client.GetAsync("/api/users/0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51/cphs", TestContext.Current.CancellationToken);
        var response = await client.GetAsync("/api/users/0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51/cphs", TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<CachedLookupResponse<List<UserHolding>>>(
            SerializerOptions,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        payload.ShouldNotBeNull();
        payload.Source.ShouldBe("cattle-api");
        payload.CachedUntilUtc.ShouldBeNull();
        var cph = payload.Data.ShouldHaveSingleItem();
        cph.Cph.ShouldBe("22/001/0001");
        cph.HoldingId.ShouldBe("holding-0001");
        cph.HoldingName.ShouldBe("Oakfield Farm");
        cph.Role.ShouldBe("Keeper");
        factory.HoldingClient.UserDetailCallCount.ShouldBe(2);
    }

    [Fact]
    public async Task GetCphsForUserShouldPassTheUserIdThroughWithoutChangingItsCase()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        await client.GetAsync("/api/users/AbC-def/cphs", TestContext.Current.CancellationToken);

        // Assert
        factory.HoldingClient.LastUserId.ShouldBe("AbC-def");
    }

    [Theory]
    [InlineData("unknown-user", HttpStatusCode.NotFound)]
    [InlineData("rejected-user", HttpStatusCode.BadRequest)]
    [InlineData("unavailable-user", HttpStatusCode.ServiceUnavailable)]
    public async Task GetCphsForUserShouldReturnProblemDetailsForCattleApiFailures(string userId, HttpStatusCode expected)
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync($"/api/users/{userId}/cphs", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(expected);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldContain($"\"status\":{(int)expected}");
    }

    [Fact]
    public async Task GetUserDetailsShouldReturnDetailsFromTheCattleApiWithoutCaching()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        await client.GetAsync("/api/users/0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);
        var response = await client.GetAsync("/api/users/0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<CachedLookupResponse<UserDetails>>(
            SerializerOptions,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        payload.ShouldNotBeNull();
        payload.Source.ShouldBe("cattle-api");
        payload.CachedUntilUtc.ShouldBeNull();
        payload.Data.Subject.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        payload.Data.DisplayName.ShouldBe("Test Keeper");
        var cph = payload.Data.Cphs.ShouldHaveSingleItem();
        cph.Cph.ShouldBe("22/001/0001");
        cph.HoldingId.ShouldBe("holding-0001");
        cph.HoldingName.ShouldBe("Oakfield Farm");
        cph.Role.ShouldBe("Keeper");
        factory.HoldingClient.UserDetailCallCount.ShouldBe(2);
    }

    [Fact]
    public async Task GetUserDetailsShouldPassTheUserIdThroughWithoutChangingItsCase()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        await client.GetAsync("/api/users/AbC-def", TestContext.Current.CancellationToken);

        // Assert
        factory.HoldingClient.LastUserId.ShouldBe("AbC-def");
    }

    [Fact]
    public async Task GetUserDetailsShouldWriteTheResponseInSnakeCase()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var body = await client.GetStringAsync("/api/users/0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);

        // Assert
        body.ShouldContain("\"display_name\":\"Test Keeper\"");
        body.ShouldContain("\"holding_name\":\"Oakfield Farm\"");
    }

    [Fact]
    public async Task GetUserDetailsShouldReturnProblemDetails404WhenTheUserIsUnknown()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/users/unknown-user", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldContain("unknown-user");
    }

    [Fact]
    public async Task GetUserDetailsShouldReturnProblemDetails400WhenTheCattleApiRejectsTheUserId()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.GetAsync("/api/users/rejected-user", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateUserShouldPassTheClaimsToTheCattleApiAndWrapTheResponse()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.PostAsync("/api/users", ClaimsBody("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51"), TestContext.Current.CancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<CachedLookupResponse<UserDetails>>(
            SerializerOptions,
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        payload.ShouldNotBeNull();
        payload.Source.ShouldBe("cattle-api");
        payload.CachedUntilUtc.ShouldBeNull();
        payload.Data.Subject.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        payload.Data.Cphs.ShouldHaveSingleItem().Cph.ShouldBe("22/001/0001");
        var claims = factory.HoldingClient.LastCreateUserRequest.ShouldNotBeNull();
        claims.Sub.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        claims.Email.ShouldBe("contact@test.com");
        claims.GivenName.ShouldBe("FirstName");
        claims.FamilyName.ShouldBe("LastName");
    }

    [Fact]
    public async Task CreateUserShouldWriteTheResponseInSnakeCase()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.PostAsync("/api/users", ClaimsBody("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51"), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        // Assert
        body.ShouldContain("\"cached_until_utc\":null");
        body.ShouldContain("\"display_name\":\"Test Keeper\"");
    }

    [Theory]
    [InlineData("rejected-user", HttpStatusCode.BadRequest)]
    [InlineData("conflict-user", HttpStatusCode.Conflict)]
    [InlineData("unavailable-user", HttpStatusCode.ServiceUnavailable)]
    public async Task CreateUserShouldReturnProblemDetailsForCattleApiFailures(string sub, HttpStatusCode expected)
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.PostAsync("/api/users", ClaimsBody(sub), TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(expected);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        body.ShouldContain($"\"status\":{(int)expected}");
    }

    [Fact]
    public async Task CreateUserShouldReturnProblemDetails400WhenTheBodyIsJsonNull()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        var client = factory.CreateAuthenticatedClient();

        // Act
        var response = await client.PostAsync(
            "/api/users",
            new StringContent("null", System.Text.Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        factory.HoldingClient.LastCreateUserRequest.ShouldBeNull();
    }
}
