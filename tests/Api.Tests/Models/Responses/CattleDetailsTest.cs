// <copyright file="CattleDetailsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class CattleDetailsTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeDetails()
    {
        // Arrange
        var details = new CattleDetails
        {
            CattleId = "1",
            Eartag = "UK123",
            Cph = "123",
            Breed = "AA",
            BreedName = "Angus",
            Species = "Cattle",
            Sex = "Female",
            DateOfBirth = new DateOnly(2020, 1, 2),
            DateRegistered = new DateOnly(2020, 1, 3),
            DateOnCph = new DateOnly(2021, 2, 3),
            CurrentLocation = new CattleLocation { Identifier = "current" },
            RegisteredLocation = new CattleLocation { Identifier = "registered" },
            DeathLocation = new CattleLocation { Identifier = "death" },
            State = "Alive",
            RestrictionStatus = "None",
            DamType = "genetic",
            GeneticDamTag = "dam",
            SurrogateTag = "surrogate",
            SireTag = "sire",
            SireName = "Bull",
        };

        // Act
        var json = JsonSerializer.Serialize(details, Options);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        root.GetProperty("cattle_id").GetString().ShouldBe("1");
        root.GetProperty("eartag").GetString().ShouldBe("UK123");
        root.GetProperty("cph").GetString().ShouldBe("123");
        root.GetProperty("breed").GetString().ShouldBe("AA");
        root.GetProperty("breed_name").GetString().ShouldBe("Angus");
        root.GetProperty("species").GetString().ShouldBe("Cattle");
        root.GetProperty("sex").GetString().ShouldBe("Female");
        root.GetProperty("date_of_birth").GetString().ShouldBe("2020-01-02");
        root.GetProperty("date_registered").GetString().ShouldBe("2020-01-03");
        root.GetProperty("date_on_cph").GetString().ShouldBe("2021-02-03");
        root.GetProperty("current_location").GetProperty("identifier").GetString().ShouldBe("current");
        root.GetProperty("registered_location").GetProperty("identifier").GetString().ShouldBe("registered");
        root.GetProperty("death_location").GetProperty("identifier").GetString().ShouldBe("death");
        root.GetProperty("state").GetString().ShouldBe("Alive");
        root.GetProperty("restriction_status").GetString().ShouldBe("None");
        root.GetProperty("dam_type").GetString().ShouldBe("genetic");
        root.GetProperty("genetic_dam_tag").GetString().ShouldBe("dam");
        root.GetProperty("surrogate_tag").GetString().ShouldBe("surrogate");
        root.GetProperty("sire_tag").GetString().ShouldBe("sire");
        root.GetProperty("sire_name").GetString().ShouldBe("Bull");

        // Act
        var restored = JsonSerializer.Deserialize<CattleDetails>(json, Options);

        // Assert
        restored.ShouldNotBeNull();
        restored.CattleId.ShouldBe("1");
        restored.Eartag.ShouldBe("UK123");
        restored.Cph.ShouldBe("123");
        restored.Breed.ShouldBe("AA");
        restored.BreedName.ShouldBe("Angus");
        restored.Species.ShouldBe("Cattle");
        restored.Sex.ShouldBe("Female");
        restored.DateOfBirth.ShouldBe(new DateOnly(2020, 1, 2));
        restored.DateRegistered.ShouldBe(new DateOnly(2020, 1, 3));
        restored.DateOnCph.ShouldBe(new DateOnly(2021, 2, 3));
        restored.CurrentLocation.ShouldNotBeNull();
        restored.CurrentLocation.Identifier.ShouldBe("current");
        restored.RegisteredLocation.ShouldNotBeNull();
        restored.RegisteredLocation.Identifier.ShouldBe("registered");
        restored.DeathLocation.ShouldNotBeNull();
        restored.DeathLocation.Identifier.ShouldBe("death");
        restored.State.ShouldBe("Alive");
        restored.RestrictionStatus.ShouldBe("None");
        restored.DamType.ShouldBe("genetic");
        restored.GeneticDamTag.ShouldBe("dam");
        restored.SurrogateTag.ShouldBe("surrogate");
        restored.SireTag.ShouldBe("sire");
        restored.SireName.ShouldBe("Bull");
    }

    [Fact]
    public void MissingOptionalPropertiesShouldRemainNull()
    {
        // Act
        var details = JsonSerializer.Deserialize<CattleDetails>("""{"cattle_id":"1","eartag":"UK123"}""", Options);

        // Assert
        details.ShouldNotBeNull();
        details.Cph.ShouldBeNull();
        details.Breed.ShouldBeNull();
        details.BreedName.ShouldBeNull();
        details.Species.ShouldBeNull();
        details.Sex.ShouldBeNull();
        details.DateOfBirth.ShouldBeNull();
        details.DateRegistered.ShouldBeNull();
        details.DateOnCph.ShouldBeNull();
        details.CurrentLocation.ShouldBeNull();
        details.RegisteredLocation.ShouldBeNull();
        details.DeathLocation.ShouldBeNull();
        details.State.ShouldBeNull();
        details.RestrictionStatus.ShouldBeNull();
        details.DamType.ShouldBeNull();
        details.GeneticDamTag.ShouldBeNull();
        details.SurrogateTag.ShouldBeNull();
        details.SireTag.ShouldBeNull();
        details.SireName.ShouldBeNull();

        // Act
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(details, Options));

        // Assert
        document.RootElement.GetProperty("cph").ValueKind.ShouldBe(JsonValueKind.Null);
        document.RootElement.GetProperty("date_of_birth").ValueKind.ShouldBe(JsonValueKind.Null);
        document.RootElement.GetProperty("current_location").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Theory]
    [InlineData("""{"eartag":"UK123"}""")]
    [InlineData("""{"cattle_id":"1"}""")]
    public void MissingRequiredPropertyShouldFailDeserialization(string json)
    {
        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<CattleDetails>(json, Options));
    }
}
