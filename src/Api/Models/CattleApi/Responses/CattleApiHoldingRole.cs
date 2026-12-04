// <copyright file="CattleApiHoldingRole.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed record CattleApiHoldingRole(
    string? Code,
    IReadOnlyList<string>? Species);
