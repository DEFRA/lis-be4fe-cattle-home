// <copyright file="CattleApiUserHoldingTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiUserHoldingTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadUserHolding()
    {
        // Arrange
        const string json = """{"cph":"12/345/6789","holdingId":"h1","holdingName":"Home farm","role":"KEEPER"}""";

        // Act
        var result = JsonSerializer.Deserialize<CattleApiUserHolding>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Cph.ShouldBe("12/345/6789");
        result.HoldingId.ShouldBe("h1");
        result.HoldingName.ShouldBe("Home farm");
        result.Role.ShouldBe("KEEPER");
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingHoldingFields()
    {
        // Act
        var result = JsonSerializer.Deserialize<CattleApiUserHolding>("""{"cph":"12/345/6789","role":null}""", Options);

        // Assert
        result.ShouldNotBeNull();
        result.Cph.ShouldBe("12/345/6789");
        result.HoldingId.ShouldBeNull();
        result.HoldingName.ShouldBeNull();
        result.Role.ShouldBeNull();
    }
}
