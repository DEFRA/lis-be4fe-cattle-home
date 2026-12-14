// <copyright file="CachedLookupResponseTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class CachedLookupResponseTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializeCachedPaginatedData()
    {
        // Arrange
        var expires = new DateTimeOffset(2024, 5, 6, 12, 30, 0, TimeSpan.FromHours(1));

        var response = new CachedLookupResponse<PaginatedResponse<EarTagSummary>>
        {
            Source = "cache",
            CachedUntilUtc = expires,
            Data = new PaginatedResponse<EarTagSummary>
            {
                Count = 1,
                TotalCount = 3,
                Page = 1,
                PageSize = 1,
                TotalPages = 3,
                HasNextPage = true,
                Items = [new EarTagSummary { Tag = "UK123", Status = "Available" }],
            },
        };

        // Act
        var json = JsonSerializer.Serialize(response, Options);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        root.GetProperty("source").GetString().ShouldBe("cache");
        root.GetProperty("cached_until_utc").GetDateTimeOffset().ShouldBe(expires);
        root.GetProperty("cached_until_utc").GetDateTimeOffset().Offset.ShouldBe(expires.Offset);

        var data = root.GetProperty("data");

        data.GetProperty("count").GetInt32().ShouldBe(1);
        data.GetProperty("total_count").GetInt32().ShouldBe(3);
        data.GetProperty("page").GetInt32().ShouldBe(1);
        data.GetProperty("page_size").GetInt32().ShouldBe(1);
        data.GetProperty("total_pages").GetInt32().ShouldBe(3);
        data.GetProperty("has_next_page").GetBoolean().ShouldBeTrue();
        data.GetProperty("has_previous_page").GetBoolean().ShouldBeFalse();
        data.GetProperty("items")[0].GetProperty("tag").GetString().ShouldBe("UK123");
        data.GetProperty("items")[0].GetProperty("status").GetString().ShouldBe("Available");

        // Act
        var restored =
            JsonSerializer.Deserialize<CachedLookupResponse<PaginatedResponse<EarTagSummary>>>(json, Options);

        // Assert
        restored.ShouldNotBeNull();
        restored.Source.ShouldBe("cache");
        restored.CachedUntilUtc.ShouldBe(expires);
        restored.Data.ShouldNotBeNull();
        restored.Data.Count.ShouldBe(1);
        restored.Data.TotalCount.ShouldBe(3);
        restored.Data.Page.ShouldBe(1);
        restored.Data.PageSize.ShouldBe(1);
        restored.Data.TotalPages.ShouldBe(3);
        restored.Data.HasNextPage.ShouldBeTrue();
        restored.Data.HasPreviousPage.ShouldBeFalse();
        restored.Data.Items.Count.ShouldBe(1);
        restored.Data.Items.Single().Tag.ShouldBe("UK123");
        restored.Data.Items.Single().Status.ShouldBe("Available");
    }

    [Fact]
    public void NullableDataAndMissingCacheExpiryShouldRemainNull()
    {
        // Act
        var response =
            JsonSerializer.Deserialize<CachedLookupResponse<EarTagSummary?>>(
                """{"source":"live","data":null}""",
                Options);

        // Assert
        response.ShouldNotBeNull();
        response.Source.ShouldBe("live");
        response.CachedUntilUtc.ShouldBeNull();
        response.Data.ShouldBeNull();

        // Act and Assert
        JsonSerializer.Serialize(response, Options)
            .ShouldBe("""{"source":"live","cached_until_utc":null,"data":null}""");
    }

    [Theory]
    [InlineData("""{"data":{"tag":"UK123","status":"Available"}}""")]
    [InlineData("""{"source":"cache"}""")]
    public void MissingRequiredPropertyShouldFailDeserialization(string json)
    {
        // Act and Assert
        Should.Throw<JsonException>(() =>
            JsonSerializer.Deserialize<CachedLookupResponse<EarTagSummary>>(json, Options));
    }

    [Fact]
    public void MissingRequiredNestedPropertyShouldFailDeserialization()
    {
        // Act and Assert
        Should.Throw<JsonException>(() =>
            JsonSerializer.Deserialize<CachedLookupResponse<EarTagSummary>>(
                """{"source":"cache","data":{"tag":"UK123"}}""", Options));
    }
}
