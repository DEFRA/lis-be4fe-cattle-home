// <copyright file="EarTagNotFoundException.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Exceptions;

public sealed class EarTagNotFoundException(string earTag)
    : Exception($"Ear tag '{earTag}' was not found.")
{
    public string EarTag { get; } = earTag;
}
