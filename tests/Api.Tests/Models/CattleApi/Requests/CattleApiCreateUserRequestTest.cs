// <copyright file="CattleApiCreateUserRequestTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Requests;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Requests;

public sealed class CattleApiCreateUserRequestTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void SerializeShouldUseOidcClaimNames()
    {
        // Arrange
        var request = new CattleApiCreateUserRequest("subject-123", "alex@example.org", "Alex", "Smith");

        // Act
        using var result = JsonDocument.Parse(JsonSerializer.Serialize(request, Options));

        // Assert
        result.RootElement.GetProperty("sub").GetString().ShouldBe("subject-123");
        result.RootElement.GetProperty("email").GetString().ShouldBe("alex@example.org");
        result.RootElement.GetProperty("given_name").GetString().ShouldBe("Alex");
        result.RootElement.GetProperty("family_name").GetString().ShouldBe("Smith");
        result.RootElement.EnumerateObject().Count().ShouldBe(4);
        result.RootElement.TryGetProperty("givenName", out _).ShouldBeFalse();
        result.RootElement.TryGetProperty("familyName", out _).ShouldBeFalse();
    }

    [Fact]
    public void DeserializeShouldReadOidcClaimNames()
    {
        // Arrange
        const string json =
            """{"sub":"subject-123","email":"alex@example.org","given_name":"Alex","family_name":"Smith"}""";

        // Act
        var result = JsonSerializer.Deserialize<CattleApiCreateUserRequest>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Sub.ShouldBe("subject-123");
        result.Email.ShouldBe("alex@example.org");
        result.GivenName.ShouldBe("Alex");
        result.FamilyName.ShouldBe("Smith");
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingClaims()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiCreateUserRequest>(
                """{"sub":"subject-123","given_name":null}""",
                Options);

        // Assert
        result.ShouldNotBeNull();
        result.Sub.ShouldBe("subject-123");
        result.Email.ShouldBeNull();
        result.GivenName.ShouldBeNull();
        result.FamilyName.ShouldBeNull();

        // Act
        using var serialized = JsonDocument.Parse(JsonSerializer.Serialize(result, Options));

        // Assert
        serialized.RootElement.GetProperty("given_name").ValueKind.ShouldBe(JsonValueKind.Null);
        serialized.RootElement.GetProperty("family_name").ValueKind.ShouldBe(JsonValueKind.Null);
    }
}
