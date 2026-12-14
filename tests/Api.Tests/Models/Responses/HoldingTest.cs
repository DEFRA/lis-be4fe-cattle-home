// <copyright file="HoldingTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class HoldingTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeHolding()
    {
        // Arrange
        var start = new DateTimeOffset(2020, 1, 2, 10, 0, 0, TimeSpan.FromHours(1));
        var end = new DateTimeOffset(2024, 3, 4, 11, 0, 0, TimeSpan.Zero);

        var holding = new Holding
        {
            Cph = "123",
            Name = "Farm",
            HoldingType = "Farm",
            Address = ["Line 1", "Line 2"],
            CorrespondenceAddress = ["Post box"],
            KeeperName = "Alex",
            StartDate = start,
            EndDate = end,
            Active = true,
        };

        // Act
        var json = JsonSerializer.Serialize(holding, Options);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        root.GetProperty("cph").GetString().ShouldBe("123");
        root.GetProperty("name").GetString().ShouldBe("Farm");
        root.GetProperty("holding_type").GetString().ShouldBe("Farm");
        root.GetProperty("address")[0].GetString().ShouldBe("Line 1");
        root.GetProperty("address")[1].GetString().ShouldBe("Line 2");
        root.GetProperty("correspondence_address")[0].GetString().ShouldBe("Post box");
        root.GetProperty("keeper_name").GetString().ShouldBe("Alex");
        root.GetProperty("start_date").GetDateTimeOffset().ShouldBe(start);
        root.GetProperty("start_date").GetDateTimeOffset().Offset.ShouldBe(start.Offset);
        root.GetProperty("end_date").GetDateTimeOffset().ShouldBe(end);
        root.GetProperty("active").GetBoolean().ShouldBeTrue();

        // Act
        var restored = JsonSerializer.Deserialize<Holding>(json, Options);

        // Assert
        restored.ShouldNotBeNull();
        restored.Cph.ShouldBe("123");
        restored.Name.ShouldBe("Farm");
        restored.HoldingType.ShouldBe("Farm");
        restored.Address.ShouldBe(["Line 1", "Line 2"]);
        restored.CorrespondenceAddress.ShouldBe(["Post box"]);
        restored.KeeperName.ShouldBe("Alex");
        restored.StartDate.ShouldBe(start);
        restored.EndDate.ShouldBe(end);
        restored.Active.ShouldBe(true);
    }

    [Fact]
    public void MissingOptionalPropertiesShouldUseDefaults()
    {
        // Act
        var holding = JsonSerializer.Deserialize<Holding>("""{"cph":"123"}""", Options);

        // Assert
        holding.ShouldNotBeNull();
        holding.Name.ShouldBeNull();
        holding.HoldingType.ShouldBeNull();
        holding.Address.ShouldBeEmpty();
        holding.CorrespondenceAddress.ShouldBeEmpty();
        holding.KeeperName.ShouldBeNull();
        holding.StartDate.ShouldBeNull();
        holding.EndDate.ShouldBeNull();
        holding.Active.ShouldBeNull();

        // Act
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(holding, Options));

        // Assert
        document.RootElement.GetProperty("address").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("correspondence_address").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("active").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public void MissingCphShouldFailDeserialization()
    {
        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<Holding>("{}", Options));
    }
}
