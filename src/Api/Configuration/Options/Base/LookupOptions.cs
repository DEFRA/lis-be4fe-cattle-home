// <copyright file="LookupOptions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration.Base;

using Defra.Livestock.Sdk.Strategies.Operations.Resilience.CircuitBreaker.Options;

public abstract class LookupOptions
{
    /// <summary>
    /// Gets the circuit breaker settings for the associated lookup.
    /// </summary>
    public CircuitBreakerOptions CircuitBreakers { get; init; } = new();
}
