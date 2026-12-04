// <copyright file="CattleApiCattleSummary.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

/// <summary>
/// One animal from the cattle API's cattle-on-holding response (camelCase JSON).
/// </summary>
public sealed record CattleApiCattleSummary(
    string? EarTag,
    DateOnly? DateBirth,
    DateOnly? DateOnCph,
    string? Sex,
    string? Breed,
    string? BreedCode,
    string? BreedName,
    string? Status);
