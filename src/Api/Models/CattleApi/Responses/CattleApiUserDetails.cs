// <copyright file="CattleApiUserDetails.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed record CattleApiUserDetails(
    string? Subject,
    string? Email,
    string? FirstName,
    string? LastName,
    string? DisplayName,
    IReadOnlyList<CattleApiUserHolding>? Cphs);
