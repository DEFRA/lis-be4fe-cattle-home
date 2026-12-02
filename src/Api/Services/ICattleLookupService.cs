// <copyright file="ICattleLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.CattleApi;
using Defra.Livestock.Be4Fe.Models.Lookups.Models;

public interface ICattleLookupService
{
    Task<CachedLookupResponse<CattleDetails>> GetCattleDetailsAsync(string cattleId, CancellationToken cancellationToken = default);
}
