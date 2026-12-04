// <copyright file="IUserLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Models.Responses;

public interface IUserLookupService
{
    Task<CachedLookupResponse<UserDetails>> GetUserDetailsAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<CachedLookupResponse<UserDetails>> CreateUserAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default);

    Task<CachedLookupResponse<List<UserHolding>>> GetCphsForUserAsync(
        string userId,
        CancellationToken cancellationToken = default);
}
