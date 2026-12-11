// <copyright file="MongoOptions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Configuration.Options;

using System.ComponentModel.DataAnnotations;

public class MongoOptions
{
    public const string SectionName = "Mongo";

    [Required]
    public required string DatabaseUri { get; init; }

    [Required]
    public required string DatabaseName { get; init; }
}
