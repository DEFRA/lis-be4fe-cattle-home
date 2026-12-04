// <copyright file="CacheLookupResult.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.Repositories.Caching;

public sealed class CacheLookupResult<T>
{
    public required T Value { get; init; }

    public required DateTimeOffset ExpiresAtUtc { get; init; }
}
