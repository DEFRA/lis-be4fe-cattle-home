// <copyright file="PaginatedResponseTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class PaginatedResponseTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    [Fact]
    public void ShouldSerializeAndDeserializePaginatedItems()
    {
        // Arrange
        var response = new PaginatedResponse<EarTagSummary>
        {
            Count = 1,
            TotalCount = 5,
            Items = [new EarTagSummary { Tag = "UK123", Status = "Available" }],
            Page = 2,
            PageSize = 1,
            TotalPages = 5,
            HasNextPage = true,
            HasPreviousPage = true,
        };

        // Act
        var json = JsonSerializer.Serialize(response, Options);
        var restored = JsonSerializer.Deserialize<PaginatedResponse<EarTagSummary>>(json, Options);

        // Assert
        json.ShouldBe(
            """{"count":1,"total_count":5,"items":[{"tag":"UK123","status":"Available"}],"page":2,"page_size":1,"total_pages":5,"has_next_page":true,"has_previous_page":true}""");

        restored.ShouldNotBeNull();
        restored.Count.ShouldBe(1);
        restored.TotalCount.ShouldBe(5);
        restored.Items.Count.ShouldBe(1);

        var item = restored.Items.Single();

        item.Tag.ShouldBe("UK123");
        item.Status.ShouldBe("Available");

        restored.Page.ShouldBe(2);
        restored.PageSize.ShouldBe(1);
        restored.TotalPages.ShouldBe(5);
        restored.HasNextPage.ShouldBeTrue();
        restored.HasPreviousPage.ShouldBeTrue();
    }

    [Fact]
    public void MissingPropertiesShouldUseDefaults()
    {
        // Act
        var response = JsonSerializer.Deserialize<PaginatedResponse<EarTagSummary>>("{}", Options);

        // Assert
        response.ShouldNotBeNull();
        response.Count.ShouldBe(0);
        response.TotalCount.ShouldBe(0);
        response.Items.ShouldBeEmpty();
        response.Page.ShouldBe(0);
        response.PageSize.ShouldBe(0);
        response.TotalPages.ShouldBe(0);
        response.HasNextPage.ShouldBeFalse();
        response.HasPreviousPage.ShouldBeFalse();

        // Act and Assert
        JsonSerializer.Serialize(response, Options).ShouldBe(
            """{"count":0,"total_count":0,"items":[],"page":0,"page_size":0,"total_pages":0,"has_next_page":false,"has_previous_page":false}""");
    }

    [Fact]
    public void MissingRequiredItemPropertyShouldFailDeserialization()
    {
        // Act and Assert
        Should.Throw<JsonException>(() =>
            JsonSerializer.Deserialize<PaginatedResponse<EarTagSummary>>("""{"items":[{"tag":"UK123"}]}""", Options));
    }
}
