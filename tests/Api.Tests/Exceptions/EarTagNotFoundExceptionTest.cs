// <copyright file="EarTagNotFoundExceptionTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Exceptions;

using Defra.Livestock.Be4Fe.Api.Exceptions;

public sealed class EarTagNotFoundExceptionTest
{
    [Fact]
    public void ShouldExposeEarTagAndMessage()
    {
        // Arrange
        const string earTag = "UK123456789012";

        // Act
        var exception = new EarTagNotFoundException(earTag: earTag);

        // Assert
        exception.ShouldBeOfType<EarTagNotFoundException>();
        exception.ShouldBeAssignableTo<Exception>();
        exception.EarTag.ShouldBe(earTag);
        exception.Message.ShouldBe($"Ear tag '{earTag}' was not found.");
    }
}
