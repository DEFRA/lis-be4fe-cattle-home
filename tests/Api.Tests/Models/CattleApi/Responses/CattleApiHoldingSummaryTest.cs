// <copyright file="CattleApiHoldingSummaryTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiHoldingSummaryTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadHoldingSummary()
    {
        // Arrange
        const string json = """
                            {
                              "cph":"12/345/6789", "name":"Home farm", "holdingType":"Farm",
                              "address":["Farm Lane", "York"], "correspondenceAddress":["PO Box 1"],
                              "keeperName":"Alex Smith", "startDate":"2020-03-04T10:30:00+01:00",
                              "endDate":"2024-05-06T09:00:00Z", "active":false
                            }
                            """;

        // Act
        var result = JsonSerializer.Deserialize<CattleApiHoldingSummary>(json, Options);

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
        result.Active.ShouldBe(false);
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingSummaryFields()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiHoldingSummary>(
                """{"cph":"12/345/6789","address":[],"active":null}""",
                Options);

        // Assert
        result.ShouldNotBeNull();
        result.Cph.ShouldBe("12/345/6789");
        result.Address.ShouldNotBeNull();
        result.Address.ShouldBeEmpty();
        result.CorrespondenceAddress.ShouldBeNull();
        result.StartDate.ShouldBeNull();
        result.EndDate.ShouldBeNull();
        result.Active.ShouldBeNull();
    }
}
