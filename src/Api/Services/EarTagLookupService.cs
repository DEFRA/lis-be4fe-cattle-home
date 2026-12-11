// <copyright file="EarTagLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Constants;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Services.Helpers;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Strategies.Operations;

/// <inheritdoc />
public sealed partial class EarTagLookupService(
    ICachedDataService cachedDataService,
    IRestStrategyFactory<EarTagLookupService> restStrategyFactory,
    ICircuitBreakerStrategyFactory<EarTagLookupService> circuitBreakerStrategyFactory,
    CattleApiOptions options,
    ILogger<EarTagLookupService> logger)
    : IEarTagLookupService
{
    public async Task<CachedLookupResponse<List<EarTagSummary>>> GetEarTagsForHoldingAsync(
        string cph,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cph);

        const string actionDescription = "Get ear tags for holding";
        const string cacheType = "ear-tags-for-holding";

        var segments = CphSegments.Parse(cph.TrimAndToUpperInvariant());
        var cacheKey = segments.ToRoute();
        var filtered = !string.IsNullOrWhiteSpace(status);

        if (filtered)
        {
            cacheKey += $"-status={Uri.EscapeDataString(status!)}";
        }

        var cached = await cachedDataService.TryGetCachedAsync<List<EarTagSummary>>(
            cacheType, cacheKey, cancellationToken);

        if (cached is not null)
        {
            LogCacheHitForEarTagsForHolding(segments.ToString(), filtered);

            return cached;
        }

        LogCacheMissForEarTagsForHolding(segments.ToString(), filtered);

        List<EarTagSummary> earTags;

        try
        {
            earTags = await circuitBreakerStrategyFactory
                .BuildCircuitBreakerStrategy()
                .WithCircuitKey("get-ear-tags-for-holding-from-cattle-api")
                .WithCancellationToken(cancellationToken)
                .WithAction(async ct => (await restStrategyFactory
                    .BuildRestStrategy()
                    .WithActionDescription(actionDescription)
                    .WithResourceUrl($"{CattleApiConstants.ApiVersion}/holdings/{segments.ToRoute()}/ear-tags")
                    .WithCancellationToken(ct)
                    .WithTimeout(options.GetEarTagsForHoldingTimeout)
                    .WithGet()
                    .WithQueryParameter(() => !string.IsNullOrWhiteSpace(status), "status", status!)
                    .ExecuteAndTransform<List<CattleApiEarTagSummary>, IReadOnlyCollection<EarTagSummary>>(summaries =>
                        [.. summaries.Select(ToEarTagSummary)])).ToList())
                .Execute<List<EarTagSummary>>();

            LogRetrievedEarTagsForHolding(earTags.Count, segments.ToString(), filtered);
        }
        catch (RestRequestException ex) when (ex.IsUnreachable(cancellationToken))
        {
            LogCattleApiUnavailable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }
        catch (RestResponseException ex) when (ex.IsNotFound())
        {
            LogHoldingNotFound(segments.ToString());

            throw new HoldingNotFoundException(segments.ToString());
        }
        catch (RestResponseException ex) when (ex.IsBadRequest())
        {
            throw new ArgumentException("The cattle API rejected the ear-tag status.", nameof(status), ex);
        }
        catch (RestResponseException ex) when (ex.IsServiceUnavailable())
        {
            LogCattleApiUnavailable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }

        return await cachedDataService.StoreAndWrapAsync(
            cacheType, cacheKey, earTags, LookupSources.CattleApi, cancellationToken);
    }

    public async Task<CachedLookupResponse<EarTagDetails>> GetEarTagAsync(
        string tag,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);

        const string actionDescription = "Get ear tag";
        const string cacheType = "ear-tag-details";

        var cached = await cachedDataService.TryGetCachedAsync<EarTagDetails>(
            cacheType, tag, cancellationToken);

        if (cached is not null)
        {
            LogCacheHitForEarTag(tag);

            return cached;
        }

        LogCacheMissForEarTag(tag);

        EarTagDetails details;

        try
        {
            details = await circuitBreakerStrategyFactory
                .BuildCircuitBreakerStrategy()
                .WithCircuitKey("get-ear-tag-from-cattle-api")
                .WithCancellationToken(cancellationToken)
                .WithAction(async ct => await restStrategyFactory
                    .BuildRestStrategy()
                    .WithActionDescription(actionDescription)
                    .WithResourceUrl($"{CattleApiConstants.ApiVersion}/ear-tags/{Uri.EscapeDataString(tag)}")
                    .WithCancellationToken(ct)
                    .WithTimeout(options.GetEarTagTimeout)
                    .WithGet()
                    .ExecuteAndTransform<CattleApiEarTag, EarTagDetails>(ToEarTagDetails))
                .Execute<EarTagDetails>();

            LogRetrievedEarTag(tag);
        }
        catch (RestRequestException ex) when (ex.IsUnreachable(cancellationToken))
        {
            LogCattleApiUnavailable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }
        catch (RestResponseException ex) when (ex.IsNotFound())
        {
            LogEarTagNotFound(tag);

            throw new EarTagNotFoundException(tag);
        }
        catch (RestResponseException ex) when (ex.IsBadRequest())
        {
            throw new ArgumentException("The cattle API rejected the ear tag.", nameof(tag), ex);
        }
        catch (RestResponseException ex) when (ex.IsServiceUnavailable())
        {
            LogCattleApiUnavailable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }

        return await cachedDataService.StoreAndWrapAsync(
            cacheType, tag, details, LookupSources.CattleApi, cancellationToken);
    }

    private static EarTagSummary ToEarTagSummary(CattleApiEarTagSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        return new EarTagSummary { Tag = summary.Tag, Status = summary.Status };
    }

    private static EarTagDetails ToEarTagDetails(CattleApiEarTag earTag)
    {
        ArgumentNullException.ThrowIfNull(earTag);
        return new EarTagDetails
        {
            Tag = earTag.Tag,
            Cph = earTag.Cph,
            Status = earTag.Status,
            IsAvailable = earTag.IsAvailable,
            Herd = earTag.Herd,
            OrderType = earTag.OrderType,
            OrderDate = earTag.OrderDate,
            StatusReason = earTag.StatusReason,
            StatusChangedBy = earTag.StatusChangedBy,
            ReprintCount = earTag.ReprintCount,
        };
    }
}
