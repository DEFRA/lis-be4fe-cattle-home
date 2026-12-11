// <copyright file="CattleApiEarTag.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

/// <summary>
/// An ear tag response from the cattle API (camelCase JSON).
/// </summary>
public sealed record CattleApiEarTag(
    string Tag,
    string Cph,
    string Status,
    bool IsAvailable,
    string? Herd,
    string? OrderType,
    DateTimeOffset? OrderDate,
    string? StatusReason,
    string? StatusChangedBy,
    int? ReprintCount);
