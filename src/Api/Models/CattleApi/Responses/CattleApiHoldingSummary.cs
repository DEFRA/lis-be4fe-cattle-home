// <copyright file="CattleApiHoldingSummary.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

/// <summary>
/// One holding from the cattle API's paginated holdings search response (camelCase JSON).
/// </summary>
public record CattleApiHoldingSummary(
    string? Cph,
    string? Name,
    string? HoldingType,
    IReadOnlyList<string>? Address,
    IReadOnlyList<string>? CorrespondenceAddress,
    string? KeeperName,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    bool? Active);
