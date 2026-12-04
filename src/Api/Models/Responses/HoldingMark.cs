// <copyright file="HoldingMark.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class HoldingMark
{
    public string? Mark { get; init; }

    public DateTimeOffset? StartDate { get; init; }

    public DateTimeOffset? EndDate { get; init; }

    public IReadOnlyCollection<string> Species { get; init; } = [];
}
