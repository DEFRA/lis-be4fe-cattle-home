// <copyright file="CattleNotFoundExceptionTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Exceptions;

using Defra.Livestock.Be4Fe.Api.Exceptions;

public sealed class CattleNotFoundExceptionTest
{
    [Fact]
    public void ShouldExposeEarTagAndMessage()
    {
        // Arrange
        const string earTag = "UK999999999999";

        // Act
        var exception = new CattleNotFoundException(earTag);

        // Assert
        exception.ShouldBeOfType<CattleNotFoundException>();
        exception.ShouldBeAssignableTo<Exception>();
        exception.EarTag.ShouldBe(earTag);
        exception.Message.ShouldBe($"Cattle '{earTag}' was not found.");
    }
}
