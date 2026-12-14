// <copyright file="HoldingNotFoundExceptionTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Exceptions;

using Defra.Livestock.Be4Fe.Api.Exceptions;

public sealed class HoldingNotFoundExceptionTest
{
    [Fact]
    public void ShouldExposeCphAndMessage()
    {
        // Arrange
        const string cph = "22/050/0050";

        // Act
        var exception = new HoldingNotFoundException(cph);

        // Assert
        exception.ShouldBeOfType<HoldingNotFoundException>();
        exception.ShouldBeAssignableTo<Exception>();
        exception.Cph.ShouldBe(cph);
        exception.Message.ShouldBe($"Holding '{cph}' was not found.");
    }
}
