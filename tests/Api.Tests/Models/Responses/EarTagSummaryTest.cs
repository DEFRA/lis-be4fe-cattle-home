// <copyright file="EarTagSummaryTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class EarTagSummaryTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeSummary()
    {
        // Arrange
        var summary = new EarTagSummary { Tag = "UK123", Status = "Available" };

        // Act
        var json = JsonSerializer.Serialize(summary, Options);
        var restored = JsonSerializer.Deserialize<EarTagSummary>(json, Options);

        // Assert
        json.ShouldBe("""{"tag":"UK123","status":"Available"}""");

        restored.ShouldNotBeNull();
        restored.Tag.ShouldBe("UK123");
        restored.Status.ShouldBe("Available");
    }

    [Theory]
    [InlineData("""{"tag":"UK123"}""")]
    [InlineData("""{"status":"Available"}""")]
    public void MissingRequiredPropertyShouldFailDeserialization(string json)
    {
        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<EarTagSummary>(json, Options));
    }
}
