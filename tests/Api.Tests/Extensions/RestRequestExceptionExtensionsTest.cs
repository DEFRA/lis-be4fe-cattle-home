// <copyright file="RestRequestExceptionExtensionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Extensions;

using Defra.Livestock.Sdk.Strategies.Exceptions;

public sealed class RestRequestExceptionExtensionsTest
{
    public static TheoryData<Exception, bool, bool> UnreachableCases => new()
    {
        { new HttpRequestException(), false, true },
        { new HttpRequestException(), true, false },
        { new OperationCanceledException(), false, true },
        { new OperationCanceledException(), true, false },
        { new TaskCanceledException(), false, true },
        { new TaskCanceledException(), true, false },
        { new InvalidOperationException(), false, false },
        { new InvalidOperationException(), true, false },
        { new InvalidOperationException("wrapper", new HttpRequestException()), false, false },
    };

    [Theory]
    [MemberData(nameof(UnreachableCases))]
    public void IsUnreachableShouldConsiderInnerExceptionAndCallerCancellation(
        Exception innerException,
        bool canceled,
        bool expected)
    {
        // Arrange
        var exception = new RestRequestException("request failed", innerException);

        // Act
        var result = exception.IsUnreachable(new CancellationToken(canceled));

        // Assert
        result.ShouldBe(expected);
    }
}
