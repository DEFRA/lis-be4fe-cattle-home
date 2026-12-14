// <copyright file="CattleSummaryTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class CattleSummaryTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeSummary()
    {
        // Arrange
        var summary = new CattleSummary
        {
            CattleId = "1",
            Eartag = "UK123",
            Breed = "Angus",
            BreedCode = "AA",
            BreedName = "Aberdeen Angus",
            DateOfBirth = new DateOnly(2020, 1, 2),
            DateOnCph = new DateOnly(2021, 3, 4),
            Sex = "Female",
            Status = "Alive",
        };

        // Act
        var json = JsonSerializer.Serialize(summary, Options);
        var restored = JsonSerializer.Deserialize<CattleSummary>(json, Options);

        // Assert
        json.ShouldBe(
            """{"cattle_id":"1","eartag":"UK123","breed":"Angus","breed_code":"AA","breed_name":"Aberdeen Angus","date_of_birth":"2020-01-02","date_on_cph":"2021-03-04","sex":"Female","status":"Alive"}""");

        restored.ShouldNotBeNull();
        restored.CattleId.ShouldBe("1");
        restored.Eartag.ShouldBe("UK123");
        restored.Breed.ShouldBe("Angus");
        restored.BreedCode.ShouldBe("AA");
        restored.BreedName.ShouldBe("Aberdeen Angus");
        restored.DateOfBirth.ShouldBe(new DateOnly(2020, 1, 2));
        restored.DateOnCph.ShouldBe(new DateOnly(2021, 3, 4));
        restored.Sex.ShouldBe("Female");
        restored.Status.ShouldBe("Alive");
    }

    [Fact]
    public void MissingOptionalPropertiesShouldRemainNull()
    {
        // Act
        var summary = JsonSerializer.Deserialize<CattleSummary>(
            """{"cattle_id":"1","eartag":"UK123","breed":"AA","sex":"Female","status":"Alive"}""", Options);

        // Assert
        summary.ShouldNotBeNull();
        summary.BreedCode.ShouldBeNull();
        summary.BreedName.ShouldBeNull();
        summary.DateOfBirth.ShouldBeNull();
        summary.DateOnCph.ShouldBeNull();
    }

    [Theory]
    [InlineData("""{"eartag":"x","breed":"x","sex":"x","status":"x"}""")]
    [InlineData("""{"cattle_id":"x","breed":"x","sex":"x","status":"x"}""")]
    [InlineData("""{"cattle_id":"x","eartag":"x","sex":"x","status":"x"}""")]
    [InlineData("""{"cattle_id":"x","eartag":"x","breed":"x","status":"x"}""")]
    [InlineData("""{"cattle_id":"x","eartag":"x","breed":"x","sex":"x"}""")]
    public void MissingRequiredPropertyShouldFailDeserialization(string json)
    {
        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<CattleSummary>(json, Options));
    }
}
