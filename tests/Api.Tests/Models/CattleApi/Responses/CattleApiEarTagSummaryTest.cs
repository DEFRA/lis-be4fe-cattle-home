// <copyright file="CattleApiEarTagSummaryTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Reflection;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiEarTagSummaryTest
{
    [Theory]
    [InlineData(nameof(CattleApiEarTagSummary.Tag))]
    [InlineData(nameof(CattleApiEarTagSummary.Status))]
    public void RequiredSummaryFieldsShouldBeNonNullable(string propertyName)
    {
        // Arrange
        var property = typeof(CattleApiEarTagSummary).GetProperty(propertyName);

        property.ShouldNotBeNull();

        // Act
        var nullability = new NullabilityInfoContext().Create(property);

        // Assert
        nullability.ReadState.ShouldBe(NullabilityState.NotNull);
    }
}
