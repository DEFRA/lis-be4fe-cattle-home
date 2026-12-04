// <copyright file="HoldingRole.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Models.Responses;

public sealed class HoldingRole
{
    public string? Code { get; init; }

    public IReadOnlyCollection<string> Species { get; init; } = [];
}
