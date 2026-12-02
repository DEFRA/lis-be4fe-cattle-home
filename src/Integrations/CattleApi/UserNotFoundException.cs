// <copyright file="UserNotFoundException.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.CattleApi;

public sealed class UserNotFoundException(string userId)
    : Exception("The user was not found.")
{
    public string UserId { get; } = userId;
}
