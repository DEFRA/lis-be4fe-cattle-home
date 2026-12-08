// <copyright file="CircuitBreakerOptions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration;

public sealed class CircuitBreakerOptions
{
    /// <summary>
    /// Gets the consecutive failure threshold for circuit breaker.
    /// </summary>
    public int? CircuitBreakerConsecutiveFailureThreshold { get; init; }

    /// <summary>
    /// Gets the failure ratio threshold for circuit breaker.
    /// </summary>
    public double? CircuitBreakerFailureRatio { get; init; }

    /// <summary>
    /// Gets the sampling duration in milliseconds for circuit breaker.
    /// </summary>
    public int? CircuitBreakerSamplingDuration { get; init; }

    /// <summary>
    /// Gets the minimum throughput for circuit breaker.
    /// </summary>
    public int? CircuitBreakerMinimumThroughput { get; init; }

    /// <summary>
    /// Gets the duration of break in milliseconds for circuit breaker.
    /// </summary>
    public int CircuitBreakerDurationOfBreak { get; init; } = 30_000;
}
