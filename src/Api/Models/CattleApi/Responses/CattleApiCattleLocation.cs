// <copyright file="CattleApiCattleLocation.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed record CattleApiCattleLocation(
    string? Identifier,
    string? SubIdentifier,
    string? FullIdentifier,
    string? Name,
    string? PremisesType);
