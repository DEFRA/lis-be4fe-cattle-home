// <copyright file="UserDetailsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class UserDetailsTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeDetails()
    {
        // Arrange
        var user = new UserDetails
        {
            Subject = "subject-1",
            Email = "alex@example.test",
            FirstName = "Alex",
            LastName = "Keeper",
            DisplayName = "Alex Keeper",
            Cphs = [new UserHolding { Cph = "123", HoldingId = "H1", HoldingName = "Farm", Role = "Keeper" }],
        };

        // Act
        var json = JsonSerializer.Serialize(user, Options);
        var restored = JsonSerializer.Deserialize<UserDetails>(json, Options);

        // Assert
        using var actual = JsonDocument.Parse(json);
        using var expected = JsonDocument.Parse(
            """{"subject":"subject-1","email":"alex@example.test","first_name":"Alex","last_name":"Keeper","display_name":"Alex Keeper","cphs":[{"cph":"123","holding_id":"H1","holding_name":"Farm","role":"Keeper"}]}""");

        JsonElement.DeepEquals(actual.RootElement, expected.RootElement).ShouldBeTrue();

        restored.ShouldNotBeNull();
        restored.Subject.ShouldBe("subject-1");
        restored.Email.ShouldBe("alex@example.test");
        restored.FirstName.ShouldBe("Alex");
        restored.LastName.ShouldBe("Keeper");
        restored.DisplayName.ShouldBe("Alex Keeper");
        restored.Cphs.Count.ShouldBe(1);

        var holding = restored.Cphs.Single();

        holding.Cph.ShouldBe("123");
        holding.HoldingId.ShouldBe("H1");
        holding.HoldingName.ShouldBe("Farm");
        holding.Role.ShouldBe("Keeper");
    }

    [Fact]
    public void MissingOptionalPropertiesShouldUseDefaults()
    {
        // Act
        var user = JsonSerializer.Deserialize<UserDetails>("""{"subject":"subject-1"}""", Options);

        // Assert
        user.ShouldNotBeNull();
        user.Email.ShouldBeNull();
        user.FirstName.ShouldBeNull();
        user.LastName.ShouldBeNull();
        user.DisplayName.ShouldBeNull();
        user.Cphs.ShouldBeEmpty();

        // Act and Assert
        JsonSerializer.Serialize(user, Options)
            .ShouldBe(
                """{"subject":"subject-1","email":null,"first_name":null,"last_name":null,"display_name":null,"cphs":[]}""");
    }

    [Fact]
    public void MissingSubjectShouldFailDeserialization()
    {
        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<UserDetails>("{}", Options));
    }

    [Fact]
    public void MissingNestedCphShouldFailDeserialization()
    {
        // Act and Assert
        Should.Throw<JsonException>(() =>
            JsonSerializer.Deserialize<UserDetails>("""{"subject":"subject-1","cphs":[{}]}""", Options));
    }
}
