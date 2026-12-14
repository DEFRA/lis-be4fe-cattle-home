// <copyright file="EarTagDetails.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class EarTagDetails
{
    public required string Tag { get; init; }

    public required string Cph { get; init; }

    public required string Status { get; init; }

    public bool IsAvailable { get; init; }

    public string? Herd { get; init; }

    public string? OrderType { get; init; }

    public DateTimeOffset? OrderDate { get; init; }

    public string? StatusReason { get; init; }

    public string? StatusChangedBy { get; init; }

    public int? ReprintCount { get; init; }
}
