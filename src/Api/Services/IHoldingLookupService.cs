// <copyright file="IHoldingLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public interface IHoldingLookupService
{
    Task<CachedLookupResponse<HoldingDetailed>> GetHoldingDetailsAsync(
        string cph,
        CancellationToken cancellationToken = default);

    Task<PaginatedResponse<Holding>> SearchHoldingsAsync(
        HoldingSearchQuery query,
        CancellationToken cancellationToken = default);
}
