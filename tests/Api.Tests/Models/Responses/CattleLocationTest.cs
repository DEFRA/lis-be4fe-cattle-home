// <copyright file="CattleLocationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class CattleLocationTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeLocation()
    {
        // Arrange
        var location = new CattleLocation
        {
            Identifier = "123",
            SubIdentifier = "456",
            FullIdentifier = "123/456",
            Name = "Farm",
            PremisesType = "Holding",
        };

        // Act
        var json = JsonSerializer.Serialize(location, Options);
        var restored = JsonSerializer.Deserialize<CattleLocation>(json, Options);

        // Assert
        json.ShouldBe(
            """{"identifier":"123","sub_identifier":"456","full_identifier":"123/456","name":"Farm","premises_type":"Holding"}""");

        restored.ShouldNotBeNull();
        restored.Identifier.ShouldBe("123");
        restored.SubIdentifier.ShouldBe("456");
        restored.FullIdentifier.ShouldBe("123/456");
        restored.Name.ShouldBe("Farm");
        restored.PremisesType.ShouldBe("Holding");
    }

    [Fact]
    public void MissingPropertiesShouldRemainNull()
    {
        // Act
        var location = JsonSerializer.Deserialize<CattleLocation>("{}", Options);

        // Assert
        location.ShouldNotBeNull();
        location.Identifier.ShouldBeNull();
        location.SubIdentifier.ShouldBeNull();
        location.FullIdentifier.ShouldBeNull();
        location.Name.ShouldBeNull();
        location.PremisesType.ShouldBeNull();

        // Act and Assert
        JsonSerializer.Serialize(location, Options).ShouldBe(
            """{"identifier":null,"sub_identifier":null,"full_identifier":null,"name":null,"premises_type":null}""");
    }
}
