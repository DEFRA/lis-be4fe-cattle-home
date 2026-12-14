// <copyright file="UserHoldingTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class UserHoldingTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeUserHolding()
    {
        // Arrange
        var holding = new UserHolding { Cph = "123", HoldingId = "H1", HoldingName = "Farm", Role = "Keeper" };

        // Act
        var json = JsonSerializer.Serialize(holding, Options);
        var restored = JsonSerializer.Deserialize<UserHolding>(json, Options);

        // Assert
        json.ShouldBe("""{"cph":"123","holding_id":"H1","holding_name":"Farm","role":"Keeper"}""");
        restored.ShouldNotBeNull();
        restored.Cph.ShouldBe("123");
        restored.HoldingId.ShouldBe("H1");
        restored.HoldingName.ShouldBe("Farm");
        restored.Role.ShouldBe("Keeper");
    }

    [Fact]
    public void MissingOptionalPropertiesShouldRemainNull()
    {
        // Act
        var holding = JsonSerializer.Deserialize<UserHolding>("""{"cph":"123"}""", Options);

        // Assert
        holding.ShouldNotBeNull();
        holding.HoldingId.ShouldBeNull();
        holding.HoldingName.ShouldBeNull();
        holding.Role.ShouldBeNull();

        // Act and Assert
        JsonSerializer.Serialize(holding, Options)
            .ShouldBe("""{"cph":"123","holding_id":null,"holding_name":null,"role":null}""");
    }

    [Fact]
    public void MissingCphShouldFailDeserialization()
    {
        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<UserHolding>("{}", Options));
    }
}
