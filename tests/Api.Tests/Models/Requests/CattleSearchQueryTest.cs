// <copyright file="CattleSearchQueryTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Requests;

using Defra.Livestock.Be4Fe.Api.Models.Requests;

public sealed class CattleSearchQueryTest
{
    [Theory]
    [InlineData(null, null, null)]
    [InlineData("", " ", "\t")]
    public void IsEmptyShouldBeTrueWhenAllFiltersAreAbsentOrWhitespace(string? eartag, string? breed, string? sex)
    {
        // Arrange
        var query = new CattleSearchQuery(eartag, breed, sex);

        // Act and Assert
        query.IsEmpty.ShouldBeTrue();
    }

    [Theory]
    [InlineData("UK123", null, null)]
    [InlineData(null, "AA", null)]
    [InlineData(null, null, "Female")]
    [InlineData(" ", "AA", null)]
    public void IsEmptyShouldBeFalseWhenAnyFilterIsPresent(string? eartag, string? breed, string? sex)
    {
        // Arrange
        var query = new CattleSearchQuery(eartag, breed, sex);

        // Act and Assert
        query.IsEmpty.ShouldBeFalse();
    }

    [Fact]
    public void DefaultsShouldBeEmpty()
    {
        // Act
        var query = new CattleSearchQuery();

        // Assert
        query.Eartag.ShouldBeNull();
        query.Breed.ShouldBeNull();
        query.Sex.ShouldBeNull();
        query.IsEmpty.ShouldBeTrue();
    }
}
