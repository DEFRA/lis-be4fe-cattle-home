// <copyright file="CattleApiHoldingRoleTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiHoldingRoleTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadRoleAndSpecies()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiHoldingRole>(
                """{"code":"KEEPER","species":["Bovine","Ovine"]}""",
                Options);

        // Assert
        result.ShouldNotBeNull();
        result.Code.ShouldBe("KEEPER");
        result.Species.ShouldNotBeNull();
        result.Species.Count.ShouldBe(2);
        result.Species[0].ShouldBe("Bovine");
        result.Species[1].ShouldBe("Ovine");
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingRoleFields()
    {
        // Act
        var result = JsonSerializer.Deserialize<CattleApiHoldingRole>("""{"species":null}""", Options);

        // Assert
        result.ShouldNotBeNull();
        result.Code.ShouldBeNull();
        result.Species.ShouldBeNull();
    }
}
