// <copyright file="CreateUserRequestTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Requests;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Requests;

public sealed class CreateUserRequestTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldDeserializeOidcClaims()
    {
        // Arrange
        const string json = """{"sub":"subject-1","email":"alex@example.test","given_name":"Alex","family_name":"Keeper"}""";

        // Act
        var request = JsonSerializer.Deserialize<CreateUserRequest>(json, Options);

        // Assert
        request.ShouldNotBeNull();
        request.Sub.ShouldBe("subject-1");
        request.Email.ShouldBe("alex@example.test");
        request.GivenName.ShouldBe("Alex");
        request.FamilyName.ShouldBe("Keeper");
    }

    [Fact]
    public void MissingClaimsShouldRemainNull()
    {
        // Arrange
        const string json = "{}";

        // Act
        var request = JsonSerializer.Deserialize<CreateUserRequest>(json, Options);

        // Assert
        request.ShouldNotBeNull();
        request.Sub.ShouldBeNull();
        request.Email.ShouldBeNull();
        request.GivenName.ShouldBeNull();
        request.FamilyName.ShouldBeNull();
    }
}
