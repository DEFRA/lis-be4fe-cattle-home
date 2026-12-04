// <copyright file="HoldingLookupService.logger.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

public partial class HoldingLookupService
{
    [LoggerMessage(LogLevel.Information, "Retrieved holding details for CPH. Cph: {Cph}")]
    partial void LogRetrievedHoldingDetailsCphCph(string cph);

    [LoggerMessage(LogLevel.Information, "Searched holdings from cattle API.")]
    partial void LogSearchedHoldings();

    [LoggerMessage(LogLevel.Information, "Retrieved holding details from the cattle API. Cph: {Cph}")]
    partial void LogRetrievedHoldingDetails(string cph);

    [LoggerMessage(LogLevel.Information,
        "Retrieved {Count} of {TotalCount} holdings from the cattle API. Page: {Page}, TotalPages: {TotalPages}, Filtered: {Filtered}")]
    partial void LogRetrievedHoldings(int count, int totalCount, int page, int totalPages, bool filtered);

    [LoggerMessage(LogLevel.Warning, "The cattle API does not know the holding. Cph: {Cph}")]
    partial void LogHoldingNotFound(string cph);

    [LoggerMessage(LogLevel.Warning, "The cattle API could not be reached. Action: {Action}")]
    partial void LogCattleApiUnreachable(string action, Exception exception);
}
