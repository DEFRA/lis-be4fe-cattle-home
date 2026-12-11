// <copyright file="CattleApiCattleLocationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiCattleLocationTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadCamelCaseLocation()
    {
        // Arrange
        const string json =
            """{"identifier":"12/345/6789","subIdentifier":"01","fullIdentifier":"12/345/6789/01","name":"Home farm","premisesType":"Farm"}""";

        // Act
        var result = JsonSerializer.Deserialize<CattleApiCattleLocation>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Identifier.ShouldBe("12/345/6789");
        result.SubIdentifier.ShouldBe("01");
        result.FullIdentifier.ShouldBe("12/345/6789/01");
        result.Name.ShouldBe("Home farm");
        result.PremisesType.ShouldBe("Farm");
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingLocationFields()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiCattleLocation>(
                """{"identifier":"12/345/6789","name":null}""",
                Options);

        // Assert
        result.ShouldNotBeNull();
        result.Identifier.ShouldBe("12/345/6789");
        result.Name.ShouldBeNull();
        result.SubIdentifier.ShouldBeNull();
        result.FullIdentifier.ShouldBeNull();
        result.PremisesType.ShouldBeNull();
    }
}
