// <copyright file="ICphLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Lookups.Models;

public interface ICphLookupService
{
    Task<CachedLookupResponse<List<CattleSummary>>> GetCattleForCphAsync(string cph, CattleSearchQuery? query = null, CancellationToken cancellationToken = default);
}
