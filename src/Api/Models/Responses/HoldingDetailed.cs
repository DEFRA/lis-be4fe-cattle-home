// <copyright file="HoldingDetailed.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class HoldingDetailed : Holding
{
    public IReadOnlyCollection<HoldingMark> HerdMarks { get; init; } = [];

    public IReadOnlyCollection<string> AllowedSpecies { get; init; } = [];

    public IReadOnlyCollection<HoldingAssociation> Associations { get; init; } = [];
}
