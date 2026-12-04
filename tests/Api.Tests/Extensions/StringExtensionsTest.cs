// <copyright file="StringExtensionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Extensions;

using System.Globalization;

public sealed class StringExtensionsTest
{
    [Theory]
    [InlineData("  hello world  ", "HELLO WORLD")]
    [InlineData("\tMixed Case\r\n", "MIXED CASE")]
    [InlineData("already UPPER", "ALREADY UPPER")]
    [InlineData("", "")]
    [InlineData(" \t\r\n", "")]
    public void TrimAndToUpperInvariantShouldTrimAndUppercase(string input, string expected)
    {
        // Arrange
        // Input and expected values are supplied by the theory.

        // Act
        var result = input.TrimAndToUpperInvariant();

        // Assert
        result.ShouldBe(expected);
    }

    [Fact]
    public void TrimAndToUpperInvariantShouldNotUseCurrentCulture()
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            // Act
            var result = "  i  ".TrimAndToUpperInvariant();

            // Assert
            result.ShouldBe("I");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void TrimAndToUpperInvariantShouldThrowForNull()
    {
        // Arrange
        string input = null!;

        // Act & Assert
        Should.Throw<NullReferenceException>(input.TrimAndToUpperInvariant);
    }
}
