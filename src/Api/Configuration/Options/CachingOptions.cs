// <copyright file="CachingOptions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration.Options;

using System.ComponentModel.DataAnnotations;

public sealed class CachingOptions
{
    public const string SectionName = "Cache";

    [Range(1, 1440)]
    public int DurationMinutes { get; init; } = 5;
}
