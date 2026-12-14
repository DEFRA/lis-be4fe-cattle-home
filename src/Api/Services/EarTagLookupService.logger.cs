// <copyright file="EarTagLookupService.logger.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

public partial class EarTagLookupService
{
    [LoggerMessage(LogLevel.Debug, "Cache hit for ear tags on holding. Cph: {Cph}, Filtered: {Filtered}")]
    partial void LogCacheHitForEarTagsForHolding(string cph, bool filtered);

    [LoggerMessage(LogLevel.Debug,
        "Cache miss for ear tags on holding. Retrieving from API. Cph: {Cph}, Filtered: {Filtered}")]
    partial void LogCacheMissForEarTagsForHolding(string cph, bool filtered);

    [LoggerMessage(LogLevel.Information,
        "Retrieved {Count} ear tags from the cattle API. Cph: {Cph}, Filtered: {Filtered}")]
    partial void LogRetrievedEarTagsForHolding(int count, string cph, bool filtered);

    [LoggerMessage(LogLevel.Warning, "The cattle API does not know the holding. Cph: {Cph}")]
    partial void LogHoldingNotFound(string cph);

    [LoggerMessage(LogLevel.Debug, "Cache hit for ear tag details. Tag: {Tag}")]
    partial void LogCacheHitForEarTag(string tag);

    [LoggerMessage(LogLevel.Debug, "Cache miss for ear tag details. Retrieving from API. Tag: {Tag}")]
    partial void LogCacheMissForEarTag(string tag);

    [LoggerMessage(LogLevel.Information, "Retrieved ear tag details from the cattle API. Tag: {Tag}")]
    partial void LogRetrievedEarTag(string tag);

    [LoggerMessage(LogLevel.Warning, "The cattle API does not know the ear tag. Tag: {Tag}")]
    partial void LogEarTagNotFound(string tag);

    [LoggerMessage(LogLevel.Warning,
        "The cattle API could not be reached or returned service unavailable. Action: {Action}")]
    partial void LogCattleApiUnavailable(string action, Exception exception);
}
