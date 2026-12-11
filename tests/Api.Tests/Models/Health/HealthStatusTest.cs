// <copyright file="HealthStatusTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Health;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Health;

public sealed class HealthStatusTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeStatus()
    {
        // Arrange
        var health = new HealthStatus { Status = "Healthy" };

        // Act
        var json = JsonSerializer.Serialize(health, Options);
        var restored = JsonSerializer.Deserialize<HealthStatus>(json, Options);

        // Assert
        json.ShouldBe("""{"status":"Healthy"}""");

        restored.ShouldNotBeNull();
        restored.Status.ShouldBe("Healthy");
    }

    [Fact]
    public void MissingStatusShouldFailDeserialization()
    {
        // Arrange
        const string json = "{}";

        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<HealthStatus>(json, Options));
    }
}
