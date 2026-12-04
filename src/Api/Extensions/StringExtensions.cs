// <copyright file="StringExtensions.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

// ReSharper disable once CheckNamespace
namespace System;

public static class StringExtensions
{
    public static string TrimAndToUpperInvariant(this string value)
    {
        return value.Trim().ToUpperInvariant();
    }
}
