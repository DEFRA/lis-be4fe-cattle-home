// <copyright file="CattleApiUserHolding.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed record CattleApiUserHolding(
    string? Cph,
    string? HoldingId,
    string? HoldingName,
    string? Role);
