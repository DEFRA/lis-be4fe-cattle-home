// <copyright file="CachedDataServiceTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Services;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Models.Repositories.Caching;
using Defra.Livestock.Be4Fe.Api.Repositories.Caching;
using Defra.Livestock.Be4Fe.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

public sealed class CachedDataServiceTest
{
    [Fact]
    public async Task StoreAndWrapShouldNotCacheAnEmptyCollection()
    {
        // Arrange
        var repository = new RecordingCacheRepository();
        var service = CreateService(repository);

        // Act
        var response = await service.StoreAndWrapAsync(
            "cattle",
            "unknown-cph",
            new List<string>(),
            "provider",
            TestContext.Current.CancellationToken);

        // Assert
        repository.WriteCount.ShouldBe(0);
        response.CachedUntilUtc.ShouldBeNull();
        response.Data.ShouldBeEmpty();
    }

    [Fact]
    public async Task StoreAndWrapShouldCacheAResultContainingData()
    {
        // Arrange
        var repository = new RecordingCacheRepository();
        var service = CreateService(repository);

        // Act
        var response = await service.StoreAndWrapAsync(
            "cattle",
            "known-cph",
            new List<string> { "animal" },
            "provider",
            TestContext.Current.CancellationToken);

        // Assert
        repository.WriteCount.ShouldBe(1);
        response.CachedUntilUtc.ShouldNotBeNull();
    }

    private static CachedDataService CreateService(IExternalDataCacheRepository repository)
    {
        return new CachedDataService(
            repository,
            Options.Create(new CachingOptions { DurationMinutes = 5 }),
            TimeProvider.System,
            NullLogger<CachedDataService>.Instance);
    }

    private sealed class RecordingCacheRepository : IExternalDataCacheRepository
    {
        public int WriteCount { get; private set; }

        public Task<CacheLookupResult<T>?> GetAsync<T>(
            string cacheType,
            string cacheKey,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<CacheLookupResult<T>?>(null);
        }

        public Task SetAsync<T>(
            string cacheType,
            string cacheKey,
            T value,
            DateTimeOffset expiresAtUtc,
            CancellationToken cancellationToken = default)
        {
            WriteCount++;
            return Task.CompletedTask;
        }
    }
}
