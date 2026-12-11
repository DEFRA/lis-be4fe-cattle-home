// <copyright file="HoldingMarkTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class HoldingMarkTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeMark()
    {
        // Arrange
        var start = new DateTimeOffset(2020, 1, 2, 10, 0, 0, TimeSpan.FromHours(1));
        var end = new DateTimeOffset(2024, 3, 4, 11, 0, 0, TimeSpan.Zero);
        var mark = new HoldingMark { Mark = "ABC", StartDate = start, EndDate = end, Species = ["Cattle", "Sheep"] };

        // Act
        var json = JsonSerializer.Serialize(mark, Options);
        using var document = JsonDocument.Parse(json);

        // Assert
        document.RootElement.GetProperty("mark").GetString().ShouldBe("ABC");
        document.RootElement.GetProperty("start_date").GetDateTimeOffset().ShouldBe(start);
        document.RootElement.GetProperty("start_date").GetDateTimeOffset().Offset.ShouldBe(start.Offset);
        document.RootElement.GetProperty("end_date").GetDateTimeOffset().ShouldBe(end);
        document.RootElement.GetProperty("species")[0].GetString().ShouldBe("Cattle");
        document.RootElement.GetProperty("species")[1].GetString().ShouldBe("Sheep");

        // Act
        var restored = JsonSerializer.Deserialize<HoldingMark>(json, Options);

        // Assert
        restored.ShouldNotBeNull();
        restored.Mark.ShouldBe("ABC");
        restored.StartDate.ShouldBe(start);
        restored.EndDate.ShouldBe(end);
        restored.Species.ShouldBe(new[] { "Cattle", "Sheep" });
    }

    [Fact]
    public void MissingPropertiesShouldUseDefaults()
    {
        // Act
        var mark = JsonSerializer.Deserialize<HoldingMark>("{}", Options);

        // Assert
        mark.ShouldNotBeNull();
        mark.Mark.ShouldBeNull();
        mark.StartDate.ShouldBeNull();
        mark.EndDate.ShouldBeNull();
        mark.Species.ShouldBeEmpty();

        // Act and Assert
        JsonSerializer.Serialize(mark, Options)
            .ShouldBe("""{"mark":null,"start_date":null,"end_date":null,"species":[]}""");
    }
}
