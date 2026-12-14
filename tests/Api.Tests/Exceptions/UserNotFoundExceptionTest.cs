// <copyright file="UserNotFoundExceptionTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Exceptions;

using Defra.Livestock.Be4Fe.Api.Exceptions;

public sealed class UserNotFoundExceptionTest
{
    [Fact]
    public void ShouldExposeUserIdAndMessage()
    {
        // Arrange
        const string userId = "unknown-user";

        // Act
        var exception = new UserNotFoundException(userId);

        // Assert
        exception.ShouldBeOfType<UserNotFoundException>();
        exception.ShouldBeAssignableTo<Exception>();
        exception.UserId.ShouldBe(userId);
        exception.Message.ShouldBe("The user was not found.");
    }
}
