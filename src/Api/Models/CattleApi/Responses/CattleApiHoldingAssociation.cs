// <copyright file="CattleApiHoldingAssociation.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed record CattleApiHoldingAssociation(
    string? CustomerNumber,
    string? Title,
    string? FirstName,
    string? LastName,
    string? Name,
    string? PartyType,
    string? Email,
    string? Mobile,
    string? Telephone,
    IReadOnlyList<string>? Address,
    IReadOnlyList<CattleApiHoldingRole>? Roles);
