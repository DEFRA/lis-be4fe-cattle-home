// <copyright file="CacheLookupResultTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Repositories.Caching;

using Defra.Livestock.Be4Fe.Api.Models.Repositories.Caching;

public sealed class CacheLookupResultTest
{
    [Fact]
    public void ShouldRetainGenericValueAndExpiry()
    {
        // Arrange
        var expiresAt = new DateTimeOffset(2025, 1, 2, 3, 4, 5, TimeSpan.Zero);

        // Act
        var result = new CacheLookupResult<IReadOnlyList<string>>
        {
            Value = ["first", "second"], ExpiresAtUtc = expiresAt,
        };

        // Assert
        result.Value.ShouldBe(["first", "second"]);
        result.ExpiresAtUtc.ShouldBe(expiresAt);
        result.ExpiresAtUtc.Offset.ShouldBe(TimeSpan.Zero);
    }
}
