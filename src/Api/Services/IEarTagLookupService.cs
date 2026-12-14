// <copyright file="IEarTagLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.Api.Models.Responses;

public interface IEarTagLookupService
{
    Task<CachedLookupResponse<List<EarTagSummary>>> GetEarTagsForHoldingAsync(
        string cph,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<CachedLookupResponse<EarTagDetails>> GetEarTagAsync(
        string tag,
        CancellationToken cancellationToken = default);
}
