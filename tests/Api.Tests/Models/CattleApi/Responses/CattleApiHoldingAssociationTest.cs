// <copyright file="CattleApiHoldingAssociationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiHoldingAssociationTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadAssociationAndRoles()
    {
        // Arrange
        const string json = """
                            {
                              "customerNumber":"C123", "title":"Ms", "firstName":"Alex", "lastName":"Smith",
                              "name":"Alex Smith", "partyType":"Person", "email":"alex@example.org",
                              "mobile":"07123456789", "telephone":"01234567890", "address":["Farm Lane", "York"],
                              "roles":[{"code":"KEEPER", "species":["Bovine", "Ovine"]}, {"code":"OWNER", "species":[]}]
                            }
                            """;

        // Act
        var result = JsonSerializer.Deserialize<CattleApiHoldingAssociation>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.CustomerNumber.ShouldBe("C123");
        result.Title.ShouldBe("Ms");
        result.FirstName.ShouldBe("Alex");
        result.LastName.ShouldBe("Smith");
        result.Name.ShouldBe("Alex Smith");
        result.PartyType.ShouldBe("Person");
        result.Email.ShouldBe("alex@example.org");
        result.Mobile.ShouldBe("07123456789");
        result.Telephone.ShouldBe("01234567890");
        result.Address.ShouldNotBeNull();
        result.Address.Count.ShouldBe(2);
        result.Address[1].ShouldBe("York");
        result.Roles.ShouldNotBeNull();
        result.Roles.Count.ShouldBe(2);
        result.Roles[0].Code.ShouldBe("KEEPER");

        var keeperSpecies = result.Roles[0].Species;

        keeperSpecies.ShouldNotBeNull();
        keeperSpecies[1].ShouldBe("Ovine");

        result.Roles[1].Code.ShouldBe("OWNER");

        var ownerSpecies = result.Roles[1].Species;

        ownerSpecies.ShouldNotBeNull();
        ownerSpecies.ShouldBeEmpty();
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingAssociationFields()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiHoldingAssociation>(
                """{"customerNumber":"C123","roles":null}""",
                Options);

        // Assert
        result.ShouldNotBeNull();
        result.CustomerNumber.ShouldBe("C123");
        result.Roles.ShouldBeNull();
        result.Address.ShouldBeNull();
        result.FirstName.ShouldBeNull();
        result.Email.ShouldBeNull();
    }
}
