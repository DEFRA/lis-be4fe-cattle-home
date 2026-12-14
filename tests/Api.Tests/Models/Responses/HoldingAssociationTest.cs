// <copyright file="HoldingAssociationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class HoldingAssociationTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeAssociation()
    {
        // Arrange
        var association = new HoldingAssociation
        {
            CustomerNumber = "C1",
            Title = "Dr",
            FirstName = "Alex",
            LastName = "Keeper",
            Name = "Alex Keeper",
            PartyType = "Person",
            Email = "alex@example.test",
            Mobile = "07123",
            Telephone = "01234",
            Address = ["Line 1"],
            Roles = [new HoldingRole { Code = "KEEPER", Species = ["Cattle"] }],
        };

        // Act
        var json = JsonSerializer.Serialize(association, Options);
        var restored = JsonSerializer.Deserialize<HoldingAssociation>(json, Options);

        // Assert
        using var actual = JsonDocument.Parse(json);
        using var expected = JsonDocument.Parse(
            """{"customer_number":"C1","title":"Dr","first_name":"Alex","last_name":"Keeper","name":"Alex Keeper","party_type":"Person","email":"alex@example.test","mobile":"07123","telephone":"01234","address":["Line 1"],"roles":[{"code":"KEEPER","species":["Cattle"]}]}""");

        JsonElement.DeepEquals(actual.RootElement, expected.RootElement).ShouldBeTrue();

        restored.ShouldNotBeNull();
        restored.CustomerNumber.ShouldBe("C1");
        restored.Title.ShouldBe("Dr");
        restored.FirstName.ShouldBe("Alex");
        restored.LastName.ShouldBe("Keeper");
        restored.Name.ShouldBe("Alex Keeper");
        restored.PartyType.ShouldBe("Person");
        restored.Email.ShouldBe("alex@example.test");
        restored.Mobile.ShouldBe("07123");
        restored.Telephone.ShouldBe("01234");
        restored.Address.ShouldBe(["Line 1"]);
        restored.Roles.Count.ShouldBe(1);

        var role = restored.Roles.Single();

        role.Code.ShouldBe("KEEPER");
        role.Species.ShouldBe(["Cattle"]);
    }

    [Fact]
    public void MissingPropertiesShouldUseDefaults()
    {
        // Act
        var association = JsonSerializer.Deserialize<HoldingAssociation>("{}", Options);

        // Assert
        association.ShouldNotBeNull();
        association.CustomerNumber.ShouldBeNull();
        association.Title.ShouldBeNull();
        association.FirstName.ShouldBeNull();
        association.LastName.ShouldBeNull();
        association.Name.ShouldBeNull();
        association.PartyType.ShouldBeNull();
        association.Email.ShouldBeNull();
        association.Mobile.ShouldBeNull();
        association.Telephone.ShouldBeNull();
        association.Address.ShouldBeEmpty();
        association.Roles.ShouldBeEmpty();

        // Act
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(association, Options));

        // Assert
        document.RootElement.GetProperty("address").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("roles").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("customer_number").ValueKind.ShouldBe(JsonValueKind.Null);
    }
}
