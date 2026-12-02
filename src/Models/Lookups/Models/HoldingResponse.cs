// <copyright file="HoldingResponse.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Models.Lookups.Models;

public class HoldingResponse
{
    public required string Cph { get; init; }

    public string? Name { get; init; }

    public string? HoldingType { get; init; }

    public IReadOnlyCollection<string> Address { get; init; } = [];

    /// <summary>
    /// Gets the address the holding's correspondence is sent to, as lines; empty when none is held.
    /// </summary>
    public IReadOnlyCollection<string> CorrespondenceAddress { get; init; } = [];

    public string? KeeperName { get; init; }

    public DateTimeOffset? StartDate { get; init; }

    public DateTimeOffset? EndDate { get; init; }

    public bool? Active { get; init; }
}
