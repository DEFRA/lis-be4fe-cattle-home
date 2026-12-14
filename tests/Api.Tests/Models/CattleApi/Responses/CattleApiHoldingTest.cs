// <copyright file="CattleApiHoldingTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiHoldingTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadHoldingWithNestedCollections()
    {
        // Arrange
        const string json = """
                            {
                              "cph":"12/345/6789", "name":"Home farm", "holdingType":"Farm",
                              "address":["Farm Lane", "York"], "correspondenceAddress":["PO Box 1"],
                              "keeperName":"Alex Smith", "startDate":"2020-03-04T10:30:00+01:00",
                              "endDate":"2024-05-06T09:00:00Z", "active":true,
                              "herdMarks":[{"mark":"AB1234", "species":["Bovine"]}],
                              "allowedSpecies":["Bovine", "Ovine"],
                              "associations":[{"customerNumber":"C123", "roles":[{"code":"KEEPER", "species":["Bovine"]}]}]
                            }
                            """;

        // Act
        var result = JsonSerializer.Deserialize<CattleApiHolding>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Cph.ShouldBe("12/345/6789");
        result.Name.ShouldBe("Home farm");
        result.HoldingType.ShouldBe("Farm");
        result.Address.ShouldNotBeNull();
        result.Address.Count.ShouldBe(2);
        result.Address[0].ShouldBe("Farm Lane");
        result.Address[1].ShouldBe("York");
        result.CorrespondenceAddress.ShouldNotBeNull();
        result.CorrespondenceAddress.Count.ShouldBe(1);
        result.CorrespondenceAddress[0].ShouldBe("PO Box 1");
        result.KeeperName.ShouldBe("Alex Smith");
        result.StartDate.ShouldBe(new DateTimeOffset(2020, 3, 4, 10, 30, 0, TimeSpan.FromHours(1)));
        result.StartDate!.Value.Offset.ShouldBe(TimeSpan.FromHours(1));
        result.EndDate.ShouldBe(new DateTimeOffset(2024, 5, 6, 9, 0, 0, TimeSpan.Zero));
        result.Active.ShouldBe(true);

        result.HerdMarks.ShouldNotBeNull();
        result.HerdMarks.Count.ShouldBe(1);
        result.HerdMarks[0].Mark.ShouldBe("AB1234");

        var herdMarkSpecies = result.HerdMarks[0].Species;

        herdMarkSpecies.ShouldNotBeNull();
        herdMarkSpecies[0].ShouldBe("Bovine");

        result.AllowedSpecies.ShouldNotBeNull();
        result.AllowedSpecies.Count.ShouldBe(2);
        result.AllowedSpecies[1].ShouldBe("Ovine");
        result.Associations.ShouldNotBeNull();
        result.Associations.Count.ShouldBe(1);
        result.Associations[0].CustomerNumber.ShouldBe("C123");

        var roles = result.Associations[0].Roles;

        roles.ShouldNotBeNull();

        roles[0].Code.ShouldBe("KEEPER");

        // Act
        using var serialized = JsonDocument.Parse(JsonSerializer.Serialize(result, Options));

        // Assert
        serialized.RootElement.GetProperty("holdingType").GetString().ShouldBe("Farm");
        serialized.RootElement.GetProperty("herdMarks")[0].GetProperty("mark").GetString().ShouldBe("AB1234");
        serialized.RootElement.GetProperty("associations")[0].GetProperty("roles")[0].GetProperty("code").GetString()
            .ShouldBe("KEEPER");

        serialized.RootElement.TryGetProperty("HoldingType", out _).ShouldBeFalse();
    }

    [Fact]
    public void DeserializeShouldDistinguishNullMissingAndEmptyCollections()
    {
        // Arrange
        const string json = """{"cph":"12/345/6789","active":null,"herdMarks":[],"allowedSpecies":null}""";

        // Act
        var result = JsonSerializer.Deserialize<CattleApiHolding>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Active.ShouldBeNull();
        result.StartDate.ShouldBeNull();
        result.EndDate.ShouldBeNull();
        result.HerdMarks.ShouldNotBeNull();
        result.HerdMarks.ShouldBeEmpty();
        result.AllowedSpecies.ShouldBeNull();
        result.Address.ShouldBeNull();
        result.Associations.ShouldBeNull();
    }
}
