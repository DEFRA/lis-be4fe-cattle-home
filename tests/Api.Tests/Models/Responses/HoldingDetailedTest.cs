// <copyright file="HoldingDetailedTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class HoldingDetailedTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeInheritedAndNestedProperties()
    {
        // Arrange
        var holding = new HoldingDetailed
        {
            Cph = "123",
            Name = "Farm",
            Address = ["Line 1"],
            CorrespondenceAddress = ["Post box"],
            HerdMarks = [new HoldingMark { Mark = "ABC", Species = ["Cattle"] }],
            AllowedSpecies = ["Cattle"],
            Associations =
                [new HoldingAssociation { FirstName = "Alex", Roles = [new HoldingRole { Code = "KEEPER" }] }],
        };

        // Act
        var json = JsonSerializer.Serialize(holding, Options);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        root.GetProperty("cph").GetString().ShouldBe("123");
        root.GetProperty("name").GetString().ShouldBe("Farm");
        root.GetProperty("address")[0].GetString().ShouldBe("Line 1");
        root.GetProperty("correspondence_address")[0].GetString().ShouldBe("Post box");
        root.GetProperty("herd_marks")[0].GetProperty("mark").GetString().ShouldBe("ABC");
        root.GetProperty("herd_marks")[0].GetProperty("species")[0].GetString().ShouldBe("Cattle");
        root.GetProperty("allowed_species")[0].GetString().ShouldBe("Cattle");
        root.GetProperty("associations")[0].GetProperty("first_name").GetString().ShouldBe("Alex");
        root.GetProperty("associations")[0].GetProperty("roles")[0].GetProperty("code").GetString().ShouldBe("KEEPER");

        // Act
        var restored = JsonSerializer.Deserialize<HoldingDetailed>(json, Options);

        // Assert
        restored.ShouldNotBeNull();
        restored.Cph.ShouldBe("123");
        restored.Name.ShouldBe("Farm");
        restored.Address.ShouldBe(new[] { "Line 1" });
        restored.CorrespondenceAddress.ShouldBe(new[] { "Post box" });
        restored.HerdMarks.Count.ShouldBe(1);
        restored.HerdMarks.Single().Mark.ShouldBe("ABC");
        restored.HerdMarks.Single().Species.ShouldBe(new[] { "Cattle" });
        restored.AllowedSpecies.ShouldBe(new[] { "Cattle" });
        restored.Associations.Count.ShouldBe(1);
        restored.Associations.Single().FirstName.ShouldBe("Alex");
        restored.Associations.Single().Roles.Count.ShouldBe(1);
        restored.Associations.Single().Roles.Single().Code.ShouldBe("KEEPER");
    }

    [Fact]
    public void MissingOptionalPropertiesShouldUseDefaults()
    {
        // Act
        var holding = JsonSerializer.Deserialize<HoldingDetailed>("""{"cph":"123"}""", Options);

        // Assert
        holding.ShouldNotBeNull();
        holding.Name.ShouldBeNull();
        holding.HoldingType.ShouldBeNull();
        holding.KeeperName.ShouldBeNull();
        holding.StartDate.ShouldBeNull();
        holding.EndDate.ShouldBeNull();
        holding.Active.ShouldBeNull();
        holding.Address.ShouldBeEmpty();
        holding.CorrespondenceAddress.ShouldBeEmpty();
        holding.HerdMarks.ShouldBeEmpty();
        holding.AllowedSpecies.ShouldBeEmpty();
        holding.Associations.ShouldBeEmpty();

        // Act
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(holding, Options));

        // Assert
        document.RootElement.GetProperty("address").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("correspondence_address").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("herd_marks").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("allowed_species").GetArrayLength().ShouldBe(0);
        document.RootElement.GetProperty("associations").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public void MissingInheritedCphShouldFailDeserialization()
    {
        // Act and Assert
        Should.Throw<JsonException>(() => JsonSerializer.Deserialize<HoldingDetailed>("{}", Options));
    }
}
