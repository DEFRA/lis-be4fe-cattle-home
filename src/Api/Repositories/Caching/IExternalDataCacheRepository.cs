// <copyright file="IExternalDataCacheRepository.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Repositories.Caching;

using Defra.Livestock.Be4Fe.Api.Models.Repositories.Caching;

public interface IExternalDataCacheRepository
{
    Task<CacheLookupResult<T>?> GetAsync<T>(string cacheType, string cacheKey, CancellationToken cancellationToken = default);

    Task SetAsync<T>(
        string cacheType,
        string cacheKey,
        T value,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default);
}
