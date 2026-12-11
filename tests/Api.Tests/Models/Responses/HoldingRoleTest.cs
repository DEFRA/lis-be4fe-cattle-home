// <copyright file="HoldingRoleTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class HoldingRoleTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeRole()
    {
        // Arrange
        var role = new HoldingRole { Code = "KEEPER", Species = ["Cattle", "Sheep"] };

        // Act
        var json = JsonSerializer.Serialize(role, Options);
        var restored = JsonSerializer.Deserialize<HoldingRole>(json, Options);

        // Assert
        json.ShouldBe("""{"code":"KEEPER","species":["Cattle","Sheep"]}""");

        restored.ShouldNotBeNull();
        restored.Code.ShouldBe("KEEPER");
        restored.Species.ShouldBe(["Cattle", "Sheep"]);
    }

    [Fact]
    public void MissingPropertiesShouldUseDefaults()
    {
        // Act
        var role = JsonSerializer.Deserialize<HoldingRole>("{}", Options);

        // Assert
        role.ShouldNotBeNull();
        role.Code.ShouldBeNull();
        role.Species.ShouldBeEmpty();

        // Act and Assert
        JsonSerializer.Serialize(role, Options).ShouldBe("""{"code":null,"species":[]}""");
    }
}
