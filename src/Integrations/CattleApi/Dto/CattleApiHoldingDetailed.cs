// <copyright file="CattleApiHoldingDetailed.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi.Dto;

/// <summary>
/// The cattle API's holding detailed response (camelCase JSON).
/// </summary>
public sealed record CattleApiHoldingDetailed(
    string? Cph,
    string? Name,
    string? HoldingType,
    IReadOnlyList<string>? Address,
    IReadOnlyList<string>? CorrespondenceAddress,
    string? KeeperName,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    bool? Active,
    IReadOnlyList<CattleApiHoldingMark>? HerdMarks,
    IReadOnlyList<string>? AllowedSpecies,
    IReadOnlyList<CattleApiHoldingAssociation>? Associations);
