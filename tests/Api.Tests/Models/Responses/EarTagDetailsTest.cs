// <copyright file="EarTagDetailsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class EarTagDetailsTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeDetails()
    {
        // Arrange
        var date = new DateTimeOffset(2024, 2, 3, 12, 30, 0, TimeSpan.FromHours(1));

        var details = new EarTagDetails
        {
            Tag = "UK123",
            Cph = "123",
            Status = "Available",
            IsAvailable = true,
            Herd = "ABC",
            OrderType = "New",
            OrderDate = date,
            StatusReason = "Issued",
            StatusChangedBy = "Alex",
            ReprintCount = 2,
        };

        // Act
        var json = JsonSerializer.Serialize(details, Options);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        root.GetProperty("tag").GetString().ShouldBe("UK123");
        root.GetProperty("cph").GetString().ShouldBe("123");
        root.GetProperty("status").GetString().ShouldBe("Available");
        root.GetProperty("is_available").GetBoolean().ShouldBeTrue();
        root.GetProperty("herd").GetString().ShouldBe("ABC");
        root.GetProperty("order_type").GetString().ShouldBe("New");
        root.GetProperty("order_date").GetDateTimeOffset().ShouldBe(date);
        root.GetProperty("order_date").GetDateTimeOffset().Offset.ShouldBe(date.Offset);
        root.GetProperty("status_reason").GetString().ShouldBe("Issued");
        root.GetProperty("status_changed_by").GetString().ShouldBe("Alex");
        root.GetProperty("reprint_count").GetInt32().ShouldBe(2);

        // Act
        var restored = JsonSerializer.Deserialize<EarTagDetails>(json, Options);

        // Assert
        restored.ShouldNotBeNull();
        restored.Tag.ShouldBe("UK123");
        restored.Cph.ShouldBe("123");
        restored.Status.ShouldBe("Available");
        restored.IsAvailable.ShouldBeTrue();
        restored.Herd.ShouldBe("ABC");
        restored.OrderType.ShouldBe("New");
        restored.OrderDate.ShouldBe(date);
        restored.StatusReason.ShouldBe("Issued");
        restored.StatusChangedBy.ShouldBe("Alex");
        restored.ReprintCount.ShouldBe(2);
    }

    [Fact]
    public void MissingOptionalPropertiesShouldUseDefaults()
    {
        // Act
        var details =
            JsonSerializer.Deserialize<EarTagDetails>("""{"tag":"UK123","cph":"123","status":"Available"}""", Options);

        // Assert
        details.ShouldNotBeNull();
        details.IsAvailable.ShouldBeFalse();
        details.Herd.ShouldBeNull();
        details.OrderType.ShouldBeNull();
        details.OrderDate.ShouldBeNull();
        details.StatusReason.ShouldBeNull();
        details.StatusChangedBy.ShouldBeNull();
        details.ReprintCount.ShouldBeNull();
    }

    [Theory]
    [InlineData("""{"cph":"123","status":"Available"}""")]
    [InlineData("""{"tag":"UK123","status":"Available"}""")]
    [InlineData("""{"tag":"UK123","cph":"123"}""")]
    public void MissingRequiredPropertyShouldFailDeserialization(string json)
    {
        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<EarTagDetails>(json, Options));
    }
}
