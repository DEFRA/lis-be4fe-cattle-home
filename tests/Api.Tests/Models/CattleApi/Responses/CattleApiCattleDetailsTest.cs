// <copyright file="CattleApiCattleDetailsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiCattleDetailsTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadCattleDetailsAndLocations()
    {
        // Arrange
        const string json = """
                            {
                              "earTag": "UK123456100001", "species": "Bovine", "sex": "Female",
                              "dateBirth": "2020-01-02", "dateRegistered": "2020-01-05", "dateOnCph": "2021-06-07",
                              "currentLocation": { "identifier": "12/345/6789", "name": "Home farm" },
                              "registeredLocation": { "identifier": "11/222/3333", "name": "Birth farm" },
                              "deathLocation": { "identifier": "99/888/7777", "name": "Other farm" },
                              "breed": "Dairy", "breedCode": "HO", "breedName": "Holstein", "state": "Alive",
                              "restrictionStatus": "None", "damType": "Genetic", "geneticDamEarTag": "DAM1",
                              "surrogateDamEarTag": "DAM2", "sireEarTag": "SIRE1", "sireName": "Bull"
                            }
                            """;

        // Act
        var result = JsonSerializer.Deserialize<CattleApiCattleDetails>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.EarTag.ShouldBe("UK123456100001");
        result.Species.ShouldBe("Bovine");
        result.Sex.ShouldBe("Female");
        result.DateBirth.ShouldBe(new DateOnly(2020, 1, 2));
        result.DateRegistered.ShouldBe(new DateOnly(2020, 1, 5));
        result.DateOnCph.ShouldBe(new DateOnly(2021, 6, 7));
        result.CurrentLocation.ShouldNotBeNull();
        result.CurrentLocation.Identifier.ShouldBe("12/345/6789");
        result.CurrentLocation.Name.ShouldBe("Home farm");
        result.RegisteredLocation.ShouldNotBeNull();
        result.RegisteredLocation.Identifier.ShouldBe("11/222/3333");
        result.DeathLocation.ShouldNotBeNull();
        result.DeathLocation.Name.ShouldBe("Other farm");
        result.Breed.ShouldBe("Dairy");
        result.BreedCode.ShouldBe("HO");
        result.BreedName.ShouldBe("Holstein");
        result.State.ShouldBe("Alive");
        result.RestrictionStatus.ShouldBe("None");
        result.DamType.ShouldBe("Genetic");
        result.GeneticDamEarTag.ShouldBe("DAM1");
        result.SurrogateDamEarTag.ShouldBe("DAM2");
        result.SireEarTag.ShouldBe("SIRE1");
        result.SireName.ShouldBe("Bull");
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingDetails()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiCattleDetails>(
                """{"earTag":"UK1","dateBirth":null,"currentLocation":null}""", Options);

        // Assert
        result.ShouldNotBeNull();
        result.EarTag.ShouldBe("UK1");
        result.DateBirth.ShouldBeNull();
        result.CurrentLocation.ShouldBeNull();
        result.RegisteredLocation.ShouldBeNull();
        result.DeathLocation.ShouldBeNull();
        result.SireName.ShouldBeNull();
    }
}
