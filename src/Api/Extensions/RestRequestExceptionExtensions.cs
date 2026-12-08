// <copyright file="RestRequestExceptionExtensions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

// ReSharper disable once CheckNamespace
namespace Defra.Livestock.Sdk.Strategies.Exceptions;

/// <summary>
/// This class provides extension methods for rest request exception. This is temporary until exception management is reviewed />.
/// </summary>
public static class RestRequestExceptionExtensions
{
    public static bool IsUnreachable(this RestRequestException exception, CancellationToken cancellationToken) =>
        (exception.InnerException is HttpRequestException or OperationCanceledException) &&
        !cancellationToken.IsCancellationRequested;
}
