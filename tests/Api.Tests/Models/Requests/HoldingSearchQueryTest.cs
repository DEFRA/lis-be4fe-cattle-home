// <copyright file="HoldingSearchQueryTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Requests;

using Defra.Livestock.Be4Fe.Api.Models.Requests;

public sealed class HoldingSearchQueryTest
{
    [Theory]
    [InlineData(null, null, null, null, null)]
    [InlineData(" ", null, null, "\t", "\r\n")]
    public void IsEmptyShouldBeTrueWhenAllValuesAreAbsentOrWhitespace(
        string? search, int? page, int? pageSize, string? sort, string? order)
    {
        // Arrange
        var query = new HoldingSearchQuery(search, page, pageSize, sort, order);

        // Act and Assert
        query.IsEmpty.ShouldBeTrue();
    }

    [Theory]
    [InlineData("farm", null, null, null, null)]
    [InlineData(null, 0, null, null, null)]
    [InlineData(null, null, 0, null, null)]
    [InlineData(null, null, null, "cph", null)]
    [InlineData(null, null, null, null, "desc")]
    public void IsEmptyShouldBeFalseWhenAnyValueIsPresent(
        string? search, int? page, int? pageSize, string? sort, string? order)
    {
        // Arrange
        var query = new HoldingSearchQuery(search, page, pageSize, sort, order);

        // Act and Assert
        query.IsEmpty.ShouldBeFalse();
    }

    [Fact]
    public void DefaultsShouldBeEmpty()
    {
        // Act
        var query = new HoldingSearchQuery();

        // Assert
        query.Search.ShouldBeNull();
        query.Page.ShouldBeNull();
        query.PageSize.ShouldBeNull();
        query.Sort.ShouldBeNull();
        query.Order.ShouldBeNull();
        query.IsEmpty.ShouldBeTrue();
    }
}
