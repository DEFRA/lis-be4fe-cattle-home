// <copyright file="CattleApiEarTagTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Reflection;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiEarTagTest
{
    [Theory]
    [InlineData(nameof(CattleApiEarTag.Tag))]
    [InlineData(nameof(CattleApiEarTag.Cph))]
    [InlineData(nameof(CattleApiEarTag.Status))]
    public void RequiredDetailFieldsShouldBeNonNullable(string propertyName)
    {
        // Arrange
        var property = typeof(CattleApiEarTag).GetProperty(propertyName);

        property.ShouldNotBeNull();

        // Act
        var nullability = new NullabilityInfoContext().Create(property);

        // Assert
        nullability.ReadState.ShouldBe(NullabilityState.NotNull);
    }
}
