// <copyright file="CattleApiEarTagSummary.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

/// <summary>
/// An ear-tag summary from the cattle API (camelCase JSON).
/// </summary>
public sealed record CattleApiEarTagSummary(string Tag, string Status);
