// <copyright file="CattleLookupService.logger.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

public partial class CattleLookupService
{
    [LoggerMessage(LogLevel.Debug, "Cache hit for cattle details. CattleId: {CattleId}")]
    partial void LogCacheHitForCattleDetailsCattleidCattleid(string cattleId);

    [LoggerMessage(LogLevel.Debug, "Cache miss for cattle details. Retrieving from API. CattleId: {CattleId}")]
    partial void LogCacheMissForCattleDetailsRetrievingFromApiCattleidCattleid(string cattleId);

    [LoggerMessage(LogLevel.Information, "Retrieved cattle details. CattleId: {CattleId}")]
    partial void LogRetrievedCattleDetailsCattleidCattleid(string cattleId);

    [LoggerMessage(LogLevel.Information, "Retrieved {Count} cattle for CPH. Cph: {Cph}")]
    partial void LogRetrievedCountCattleForCphCphCph(int count, string cph);

    [LoggerMessage(LogLevel.Information,
        "Retrieved {Count} cattle from the cattle API. Cph: {Cph}, Filtered: {Filtered}")]
    partial void LogRetrievedCattleForHolding(int count, string cph, bool filtered);

    [LoggerMessage(LogLevel.Warning, "The cattle API does not know the holding. Cph: {Cph}")]
    partial void LogHoldingNotFound(string cph);

    [LoggerMessage(LogLevel.Information, "Retrieved cattle details from the cattle API. EarTag: {EarTag}")]
    partial void LogRetrievedCattleDetails(string earTag);

    [LoggerMessage(LogLevel.Warning, "The cattle API does not know the animal. EarTag: {EarTag}")]
    partial void LogCattleNotFound(string earTag);

    [LoggerMessage(LogLevel.Warning, "The cattle API could not be reached. Action: {Action}")]
    partial void LogCattleApiUnreachable(string action, Exception exception);
}
