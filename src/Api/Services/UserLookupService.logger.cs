// <copyright file="UserLookupService.logger.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

public partial class UserLookupService
{
    // The Defra ID subject is personal data, so it is never logged.
    [LoggerMessage(LogLevel.Information, "Retrieved {Count} CPHs for the user from the cattle API.")]
    partial void LogRetrievedCphsForUser(int count);

    [LoggerMessage(LogLevel.Information, "Retrieved user details with {Count} CPHs from the cattle API.")]
    partial void LogRetrievedUserDetails(int count);

    [LoggerMessage(LogLevel.Warning, "The cattle API does not know the user.")]
    partial void LogUserNotFound();

    [LoggerMessage(LogLevel.Information,
        "Created or refreshed the user account with {Count} CPHs through the cattle API.")]
    partial void LogCreatedUser(int count);

    [LoggerMessage(LogLevel.Warning, "The cattle API refused the user account: the email belongs to another account.")]
    partial void LogUserConflict();

    [LoggerMessage(LogLevel.Warning, "The cattle API is temporarily unavailable. Action: {Action}")]
    partial void LogCattleApiUnavailable(string action);

    [LoggerMessage(LogLevel.Warning, "The cattle API could not be reached. Action: {Action}")]
    partial void LogCattleApiUnreachable(string action, Exception exception);
}
