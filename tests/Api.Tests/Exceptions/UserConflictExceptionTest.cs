// <copyright file="UserConflictExceptionTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Exceptions;

using Defra.Livestock.Be4Fe.Api.Exceptions;

public sealed class UserConflictExceptionTest
{
    [Fact]
    public void ShouldExposeUserIdAndMessage()
    {
        // Arrange
        const string userId = "testuser@test.com";

        // Act
        var exception = new UserConflictException(userId);

        // Assert
        exception.ShouldBeOfType<UserConflictException>();
        exception.ShouldBeAssignableTo<Exception>();
        exception.UserId.ShouldBe(userId);
        exception.Message.ShouldBe("The email address is already associated with a different user account.");
    }
}
