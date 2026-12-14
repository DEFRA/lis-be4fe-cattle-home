// <copyright file="CattleApiCattleSummaryTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiCattleSummaryTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadCamelCaseSummary()
    {
        // Arrange
        const string json =
            """{"earTag":"UK123456100001","dateBirth":"2020-01-02","dateOnCph":"2021-06-07","sex":"Female","breed":"Dairy","breedCode":"HO","breedName":"Holstein","status":"Alive"}""";

        // Act
        var result = JsonSerializer.Deserialize<CattleApiCattleSummary>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.EarTag.ShouldBe("UK123456100001");
        result.DateBirth.ShouldBe(new DateOnly(2020, 1, 2));
        result.DateOnCph.ShouldBe(new DateOnly(2021, 6, 7));
        result.Sex.ShouldBe("Female");
        result.Breed.ShouldBe("Dairy");
        result.BreedCode.ShouldBe("HO");
        result.BreedName.ShouldBe("Holstein");
        result.Status.ShouldBe("Alive");
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingSummaryFields()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiCattleSummary>("""{"earTag":"UK1","dateBirth":null}""", Options);

        // Assert
        result.ShouldNotBeNull();
        result.EarTag.ShouldBe("UK1");
        result.DateBirth.ShouldBeNull();
        result.DateOnCph.ShouldBeNull();
        result.BreedName.ShouldBeNull();
        result.Status.ShouldBeNull();
    }
}
