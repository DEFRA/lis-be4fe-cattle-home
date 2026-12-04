// <copyright file="ICattleLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public interface ICattleLookupService
{
    Task<CachedLookupResponse<CattleDetails>> GetCattleDetailsAsync(
        string cattleId,
        CancellationToken cancellationToken = default);

    Task<CachedLookupResponse<List<CattleSummary>>> GetCattleForCphAsync(
        string cph,
        CattleSearchQuery? query = null,
        CancellationToken cancellationToken = default);
}
