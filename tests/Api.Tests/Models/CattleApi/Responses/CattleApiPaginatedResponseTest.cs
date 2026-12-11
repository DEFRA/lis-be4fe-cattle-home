// <copyright file="CattleApiPaginatedResponseTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiPaginatedResponseTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadCattlePageAndMetadata()
    {
        // Arrange
        const string json = """
                            {
                              "count":2, "totalCount":5, "items":[
                                {"earTag":"UK1", "dateBirth":"2020-01-02", "status":"Alive"},
                                {"earTag":"UK2", "dateBirth":"2021-06-07", "status":"Moved"}
                              ], "page":2, "pageSize":2, "totalPages":3, "hasNextPage":true, "hasPreviousPage":true
                            }
                            """;

        // Act
        var result = JsonSerializer.Deserialize<CattleApiPaginatedResponse<CattleApiCattleSummary>>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBe(2);
        result.TotalCount.ShouldBe(5);
        result.Page.ShouldBe(2);
        result.PageSize.ShouldBe(2);
        result.TotalPages.ShouldBe(3);
        result.HasNextPage.ShouldBeTrue();
        result.HasPreviousPage.ShouldBeTrue();
        result.Items.ShouldNotBeNull();
        result.Items.Count.ShouldBe(2);
        result.Items[0].EarTag.ShouldBe("UK1");
        result.Items[0].DateBirth.ShouldBe(new DateOnly(2020, 1, 2));
        result.Items[1].EarTag.ShouldBe("UK2");
        result.Items[1].Status.ShouldBe("Moved");

        // Act
        using var serialized = JsonDocument.Parse(JsonSerializer.Serialize(result, Options));

        // Assert
        serialized.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(5);
        serialized.RootElement.GetProperty("pageSize").GetInt32().ShouldBe(2);
        serialized.RootElement.GetProperty("hasNextPage").GetBoolean().ShouldBeTrue();
        serialized.RootElement.GetProperty("items")[0].GetProperty("earTag").GetString().ShouldBe("UK1");
        serialized.RootElement.TryGetProperty("TotalCount", out _).ShouldBeFalse();
    }

    [Fact]
    public void DeserializeShouldSupportAnotherItemType()
    {
        // Arrange
        const string json = """
                            {"count":1,"totalCount":1,"items":[{"cph":"12/345/6789","holdingName":"Home farm"}],
                             "page":1,"pageSize":10,"totalPages":1,"hasNextPage":false,"hasPreviousPage":false}
                            """;

        // Act
        var result = JsonSerializer.Deserialize<CattleApiPaginatedResponse<CattleApiUserHolding>>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Count.ShouldBe(1);
        result.TotalCount.ShouldBe(1);
        result.Page.ShouldBe(1);
        result.PageSize.ShouldBe(10);
        result.TotalPages.ShouldBe(1);
        result.HasNextPage.ShouldBeFalse();
        result.HasPreviousPage.ShouldBeFalse();
        result.Items.ShouldNotBeNull();
        result.Items.Count.ShouldBe(1);
        result.Items[0].Cph.ShouldBe("12/345/6789");
        result.Items[0].HoldingName.ShouldBe("Home farm");
    }

    [Fact]
    public void DeserializeShouldDistinguishEmptyNullAndMissingItems()
    {
        // Act
        var empty = JsonSerializer.Deserialize<CattleApiPaginatedResponse<CattleApiHoldingSummary>>(
            """{"items":[]}""",
            Options);

        var nullItems =
            JsonSerializer.Deserialize<CattleApiPaginatedResponse<CattleApiHoldingSummary>>(
                """{"items":null}""",
                Options);
        var missing = JsonSerializer.Deserialize<CattleApiPaginatedResponse<CattleApiHoldingSummary>>("{}", Options);

        // Assert
        empty.ShouldNotBeNull();
        empty.Items.ShouldNotBeNull();
        empty.Items.ShouldBeEmpty();
        nullItems.ShouldNotBeNull();
        nullItems.Items.ShouldBeNull();
        missing.ShouldNotBeNull();
        missing.Items.ShouldBeNull();
        missing.Count.ShouldBe(0);
        missing.HasNextPage.ShouldBeFalse();
    }
}
