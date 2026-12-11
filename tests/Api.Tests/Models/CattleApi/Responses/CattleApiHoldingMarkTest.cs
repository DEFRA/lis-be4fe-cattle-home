// <copyright file="CattleApiHoldingMarkTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiHoldingMarkTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadMarkDatesAndSpecies()
    {
        // Arrange
        const string json =
            """{"mark":"AB1234","startDate":"2020-03-04T10:30:00+01:00","endDate":"2024-05-06T09:00:00Z","species":["Bovine","Ovine"]}""";

        // Act
        var result = JsonSerializer.Deserialize<CattleApiHoldingMark>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Mark.ShouldBe("AB1234");
        result.StartDate.ShouldBe(new DateTimeOffset(2020, 3, 4, 10, 30, 0, TimeSpan.FromHours(1)));
        result.StartDate!.Value.Offset.ShouldBe(TimeSpan.FromHours(1));
        result.EndDate.ShouldBe(new DateTimeOffset(2024, 5, 6, 9, 0, 0, TimeSpan.Zero));
        result.Species.ShouldNotBeNull();
        result.Species.Count.ShouldBe(2);
        result.Species[0].ShouldBe("Bovine");
        result.Species[1].ShouldBe("Ovine");
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingMarkFields()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiHoldingMark>(
                """{"mark":"AB1234","endDate":null,"species":[]}""",
                Options);

        // Assert
        result.ShouldNotBeNull();
        result.Mark.ShouldBe("AB1234");
        result.StartDate.ShouldBeNull();
        result.EndDate.ShouldBeNull();
        result.Species.ShouldNotBeNull();
        result.Species.ShouldBeEmpty();
    }
}
