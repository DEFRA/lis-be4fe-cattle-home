// <copyright file="HoldingLookupService.cs" company="Defra">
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
public sealed partial class HoldingLookupService : IHoldingLookupService
{
    private readonly IRestStrategyFactory<HoldingLookupService> restStrategyFactory;
    private readonly ICircuitBreakerStrategyFactory<HoldingLookupService> circuitBreakerStrategyFactory;
    private readonly CattleApiOptions options;
    private readonly ILogger<HoldingLookupService> logger;

    public HoldingLookupService(
        IRestStrategyFactory<HoldingLookupService> restStrategyFactory,
        ICircuitBreakerStrategyFactory<HoldingLookupService> circuitBreakerStrategyFactory,
        CattleApiOptions options,
        ILogger<HoldingLookupService> logger)
    {
        this.restStrategyFactory = restStrategyFactory;
        this.circuitBreakerStrategyFactory = circuitBreakerStrategyFactory;
        this.options = options;
        this.logger = logger;
    }

    public async Task<CachedLookupResponse<HoldingDetailed>> GetHoldingDetailsAsync(
        string cph,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cph);

        const string actionDescription = "Get holding details";

        var normalisedCph = cph.TrimAndToUpperInvariant();
        var segments = CphSegments.Parse(normalisedCph);

        HoldingDetailed details;

        try
        {
            details = await circuitBreakerStrategyFactory
                .BuildCircuitBreakerStrategy()
                .WithCircuitKey("get-holding-from-cattle-api")
                .WithCancellationToken(cancellationToken)
                .WithAction(async ct => await restStrategyFactory
                    .BuildRestStrategy()
                    .WithActionDescription(actionDescription)
                    .WithResourceUrl($"{CattleApiConstants.ApiVersion}/holdings/{segments.ToRoute()}")
                    .WithCancellationToken(ct)
                    .WithTimeout(options.GetHoldingDetailsTimeout)
                    .WithGet()
                    .ExecuteAndTransform<CattleApiHoldingDetailed, HoldingDetailed>(holding =>
                        ToHoldingDetails(segments, holding)))
                .Execute<HoldingDetailed>();

            LogRetrievedHoldingDetails(segments.ToString());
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

        LogRetrievedHoldingDetailsCphCph(normalisedCph);

        return new CachedLookupResponse<HoldingDetailed>
        {
            Source = LookupSources.CattleApi, CachedUntilUtc = null, Data = details,
        };
    }

    public async Task<PaginatedResponse<Holding>> SearchHoldingsAsync(
        HoldingSearchQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        const string actionDescription = "Search holdings";

        PaginatedResponse<Holding> result;

        try
        {
            result = await circuitBreakerStrategyFactory
                .BuildCircuitBreakerStrategy()
                .WithCircuitKey("search-holdings-from-cattle-api")
                .WithCancellationToken(cancellationToken)
                .WithAction(async ct => await restStrategyFactory
                    .BuildRestStrategy()
                    .WithActionDescription(actionDescription)
                    .WithResourceUrl($"{CattleApiConstants.ApiVersion}/holdings")
                    .WithCancellationToken(ct)
                    .WithTimeout(options.SearchHoldingsTimeout)
                    .WithGet()
                    .WithQueryParameter(
                        () => !string.IsNullOrWhiteSpace(query.Search),
                        "Search",
                        query.Search?.Trim() ?? string.Empty)
                    .WithQueryParameter(() => query.Page.HasValue, "Page", query.Page?.ToString()!)
                    .WithQueryParameter(() => query.PageSize.HasValue, "PageSize", query.PageSize?.ToString()!)
                    .WithQueryParameter(() => !string.IsNullOrWhiteSpace(query.Sort), "Sort", query.Sort?.Trim()!)
                    .WithQueryParameter(() => !string.IsNullOrWhiteSpace(query.Order), "Order", query.Order!)
                    .ExecuteAndTransform<CattleApiPaginatedResponse<CattleApiHoldingSummary>,
                        PaginatedResponse<Holding>>(
                        ToPaginatedHoldings))
                .Execute<PaginatedResponse<Holding>>();

            LogRetrievedHoldings(result.Items.Count, result.TotalCount, result.Page, result.TotalPages, !query.IsEmpty);
        }
        catch (RestRequestException ex) when (ex.IsUnreachable(cancellationToken))
        {
            LogCattleApiUnreachable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }
        catch (RestResponseException ex) when (ex.IsBadRequest())
        {
            throw new ArgumentException("The cattle API rejected the holdings search query.", nameof(query), ex);
        }

        LogSearchedHoldings();

        return result;
    }

#pragma warning disable SA1204
    private static HoldingDetailed ToHoldingDetails(CphSegments cphSegments, CattleApiHoldingDetailed holdingDetailed)
#pragma warning restore SA1204
    {
        ArgumentNullException.ThrowIfNull(holdingDetailed);

        return new HoldingDetailed
        {
            Cph = string.IsNullOrWhiteSpace(holdingDetailed.Cph) ? cphSegments.ToString() : holdingDetailed.Cph,
            Name = holdingDetailed.Name,
            HoldingType = holdingDetailed.HoldingType,
            KeeperName = holdingDetailed.KeeperName,
            StartDate = holdingDetailed.StartDate,
            EndDate = holdingDetailed.EndDate,
            Active = holdingDetailed.Active,
            Address = holdingDetailed.Address ?? [],
            CorrespondenceAddress = holdingDetailed.CorrespondenceAddress ?? [],
            HerdMarks = holdingDetailed.HerdMarks?.Select(m => new HoldingMark
            {
                Mark = m.Mark, StartDate = m.StartDate, EndDate = m.EndDate, Species = m.Species ?? [],
            }).ToList() ?? [],
            AllowedSpecies = holdingDetailed.AllowedSpecies ?? [],
            Associations = holdingDetailed.Associations?.Select(a => new HoldingAssociation
            {
                CustomerNumber = a.CustomerNumber,
                Title = a.Title,
                FirstName = a.FirstName,
                LastName = a.LastName,
                Name = a.Name,
                PartyType = a.PartyType,
                Email = a.Email,
                Mobile = a.Mobile,
                Telephone = a.Telephone,
                Address = a.Address ?? [],
                Roles = a.Roles?.Select(r => new HoldingRole { Code = r.Code, Species = r.Species ?? [], })
                    .ToList() ?? [],
            }).ToList() ?? [],
        };
    }

    private static Holding ToHoldingSummary(CattleApiHoldingSummary holding)
    {
        ArgumentNullException.ThrowIfNull(holding);

        return new Holding
        {
            Cph = holding.Cph ?? string.Empty,
            Name = holding.Name,
            HoldingType = holding.HoldingType,
            Address = holding.Address ?? [],
            CorrespondenceAddress = holding.CorrespondenceAddress ?? [],
            KeeperName = holding.KeeperName,
            StartDate = holding.StartDate,
            EndDate = holding.EndDate,
            Active = holding.Active,
        };
    }

    private static PaginatedResponse<Holding> ToPaginatedHoldings(
        CattleApiPaginatedResponse<CattleApiHoldingSummary> response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return new PaginatedResponse<Holding>
        {
            Count = response.Count,
            TotalCount = response.TotalCount,
            Items = (response.Items ?? []).Select(ToHoldingSummary).ToList(),
            Page = response.Page,
            PageSize = response.PageSize,
            TotalPages = response.TotalPages,
            HasNextPage = response.HasNextPage,
            HasPreviousPage = response.HasPreviousPage,
        };
    }
}
