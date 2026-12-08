// <copyright file="CattleLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Constants;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;
using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Services.Helpers;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Strategies.Operations;

/// <inheritdoc />
public sealed partial class CattleLookupService : ICattleLookupService
{
    private readonly ICachedDataService cachedDataService;
    private readonly IRestStrategyFactory<CattleLookupService> restStrategyFactory;
    private readonly ICircuitBreakerStrategyFactory<CattleLookupService> circuitBreakerStrategyFactory;
    private readonly CattleApiOptions options;
    private readonly ILogger<CattleLookupService> logger;

    public CattleLookupService(
        ICachedDataService cachedDataService,
        IRestStrategyFactory<CattleLookupService> restStrategyFactory,
        ICircuitBreakerStrategyFactory<CattleLookupService> circuitBreakerStrategyFactory,
        CattleApiOptions options,
        ILogger<CattleLookupService> logger)
    {
        this.cachedDataService = cachedDataService;
        this.restStrategyFactory = restStrategyFactory;
        this.circuitBreakerStrategyFactory = circuitBreakerStrategyFactory;
        this.options = options;
        this.logger = logger;
    }

    public async Task<CachedLookupResponse<CattleDetails>> GetCattleDetailsAsync(
        string cattleId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cattleId);

        const string actionDescription = "Get cattle details";

        var normalisedCattleId = cattleId.TrimAndToUpperInvariant();

        CattleDetails details;

        var cached = await cachedDataService
            .TryGetCachedAsync<CattleDetails>(
                "cattle-details",
                normalisedCattleId,
                cancellationToken);

        if (cached is not null)
        {
            LogCacheHitForCattleDetailsCattleidCattleid(normalisedCattleId);

            return cached;
        }

        LogCacheMissForCattleDetailsRetrievingFromApiCattleidCattleid(normalisedCattleId);

        try
        {
            details = await circuitBreakerStrategyFactory
                .BuildCircuitBreakerStrategy()
                .WithCircuitKey("get-animal-details-from-cattle-api")
                .WithCancellationToken(cancellationToken)
                .WithAction(async ct => await restStrategyFactory
                    .BuildRestStrategy()
                    .WithActionDescription(actionDescription)
                    .WithResourceUrl(
                        $"{CattleApiConstants.ApiVersion}/cattle/{Uri.EscapeDataString(normalisedCattleId)}")
                    .WithCancellationToken(ct)
                    .WithTimeout(options.GetCattleDetailsTimeout)
                    .WithGet()
                    .ExecuteAndTransform<CattleApiCattleDetails, CattleDetails>(ToCattleDetails))
                .Execute<CattleDetails>();

            LogRetrievedCattleDetails(normalisedCattleId);
        }
        catch (RestRequestException ex) when (ex.IsUnreachable(cancellationToken))
        {
            LogCattleApiUnreachable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }
        catch (RestResponseException ex) when (ex.IsNotFound())
        {
            LogCattleNotFound(normalisedCattleId);

            throw new CattleNotFoundException(normalisedCattleId);
        }

        LogRetrievedCattleDetailsCattleidCattleid(normalisedCattleId);

        return await cachedDataService
            .StoreAndWrapAsync(
                "cattle-details",
                normalisedCattleId,
                details,
                LookupSources.CattleApi,
                cancellationToken);
    }

    public async Task<CachedLookupResponse<List<CattleSummary>>> GetCattleForCphAsync(
        string cph,
        CattleSearchQuery? query = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cph);

        const string actionDescription = "Search cattle on holding";

        var normalisedCph = cph.TrimAndToUpperInvariant();
        var segments = CphSegments.Parse(normalisedCph);

        query ??= new CattleSearchQuery();

        List<CattleSummary> cattle;

        try
        {
            cattle = await circuitBreakerStrategyFactory
                .BuildCircuitBreakerStrategy()
                .WithCircuitKey("get-animals-on-holding-from-cattle-api")
                .WithCancellationToken(cancellationToken)
                .WithAction(async ct => (await restStrategyFactory
                    .BuildRestStrategy()
                    .WithActionDescription(actionDescription)
                    .WithResourceUrl($"{CattleApiConstants.ApiVersion}/holdings/{segments.ToRoute()}/cattle")
                    .WithCancellationToken(ct)
                    .WithTimeout(options.SearchCattleTimeout)
                    .WithGet()
                    .WithQueryParameter(() => !string.IsNullOrWhiteSpace(query.Eartag), "earTag", query.Eartag?.Trim()!)
                    .WithQueryParameter(() => !string.IsNullOrWhiteSpace(query.Breed), "breed", query.Breed?.Trim()!)
                    .WithQueryParameter(() => !string.IsNullOrWhiteSpace(query.Sex), "sex", query.Sex?.Trim()!)
                    .ExecuteAndTransform<List<CattleApiCattleSummary>, IReadOnlyCollection<CattleSummary>>(list =>
                        [.. list.Select(ToCattleSummary)])).ToList())
                .Execute<List<CattleSummary>>();

            LogRetrievedCattleForHolding(cattle.Count, segments.ToString(), !query.IsEmpty);
        }
        catch (RestRequestException ex) when (ex.IsUnreachable(cancellationToken))
        {
            LogCattleApiUnreachable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }
        catch (RestResponseException ex) when (ex.IsNotFound())
        {
            LogHoldingNotFound(segments.ToString());

            throw new HoldingNotFoundException(segments.ToString());
        }
        catch (RestResponseException ex) when (ex.IsBadRequest())
        {
            throw new ArgumentException($"The cattle API rejected CPH '{segments}'.", nameof(cph), ex);
        }

        LogRetrievedCountCattleForCphCphCph(cattle.Count, normalisedCph);

        return new CachedLookupResponse<List<CattleSummary>>
        {
            Source = LookupSources.CattleApi, CachedUntilUtc = null, Data = cattle,
        };
    }

#pragma warning disable SA1204
    private static CattleSummary ToCattleSummary(CattleApiCattleSummary cattle)
#pragma warning restore SA1204
    {
        ArgumentNullException.ThrowIfNull(cattle);
        var earTag = cattle.EarTag ?? string.Empty;
        return new CattleSummary
        {
            CattleId = earTag,
            Eartag = earTag,
            Breed = cattle.Breed ?? cattle.BreedName ?? string.Empty,
            BreedCode = cattle.BreedCode,
            BreedName = cattle.BreedName,
            DateOfBirth = cattle.DateBirth,
            DateOnCph = cattle.DateOnCph,
            Sex = cattle.Sex ?? string.Empty,
            Status = cattle.Status ?? string.Empty,
        };
    }

    private static CattleDetails ToCattleDetails(CattleApiCattleDetails cattle)
    {
        ArgumentNullException.ThrowIfNull(cattle);

        var earTag = cattle.EarTag ?? string.Empty;

        return new CattleDetails
        {
            CattleId = earTag,
            Eartag = earTag,
            Cph = null,
            Breed = cattle.BreedCode,
            BreedName = cattle.BreedName ?? cattle.Breed,
            Species = cattle.Species,
            Sex = cattle.Sex,
            DateOfBirth = cattle.DateBirth,
            DateRegistered = cattle.DateRegistered,
            DateOnCph = cattle.DateOnCph,
            CurrentLocation = ToCattleLocation(cattle.CurrentLocation),
            RegisteredLocation = ToCattleLocation(cattle.RegisteredLocation),
            DeathLocation = ToCattleLocation(cattle.DeathLocation),
            State = cattle.State,
            RestrictionStatus = cattle.RestrictionStatus,
            DamType = cattle.DamType,
            GeneticDamTag = cattle.GeneticDamEarTag,
            SurrogateTag = cattle.SurrogateDamEarTag,
            SireTag = cattle.SireEarTag,
            SireName = cattle.SireName,
        };
    }

    private static CattleLocation? ToCattleLocation(CattleApiCattleLocation? location) => location is null
        ? null
        : new CattleLocation
        {
            Identifier = location.Identifier,
            SubIdentifier = location.SubIdentifier,
            FullIdentifier = location.FullIdentifier,
            Name = location.Name,
            PremisesType = location.PremisesType,
        };
}
