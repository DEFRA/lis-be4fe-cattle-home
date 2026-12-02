// <copyright file="UsersEndpoints.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Endpoints.Users;

using Defra.Livestock.Be4Fe.Api.Authentication;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Models.Lookups.Models;

public static class UsersEndpoints
{
    public static IEndpointRouteBuilder UseUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api")
            .RequireServiceToServiceAuthorization()
            .WithTags(OpenApiMetadata.Tag);

        group.MapGet(RouteNames.Users + "/{userId}/cphs", GetCphsForUser)
            .WithName(OpenApiMetadata.GetCphsForUser.Name)
            .WithSummary(OpenApiMetadata.GetCphsForUser.Summary)
            .WithDescription(OpenApiMetadata.GetCphsForUser.Description)
            .Produces<CachedLookupResponse<List<UserHolding>>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet(RouteNames.Users + "/{userId}", GetUserDetails)
            .WithName(OpenApiMetadata.GetUserDetails.Name)
            .WithSummary(OpenApiMetadata.GetUserDetails.Summary)
            .WithDescription(OpenApiMetadata.GetUserDetails.Description)
            .Produces<CachedLookupResponse<UserDetails>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost(RouteNames.Users, CreateUser)
            .WithName(OpenApiMetadata.CreateUser.Name)
            .WithSummary(OpenApiMetadata.CreateUser.Summary)
            .WithDescription(OpenApiMetadata.CreateUser.Description)
            .Accepts<CreateUserRequest>("application/json")
            .Produces<CachedLookupResponse<UserDetails>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<IResult> GetCphsForUser(
        string userId,
        IUserLookupService userLookupService,
        CancellationToken cancellationToken)
    {
        var response = await userLookupService.GetCphsForUserAsync(userId, cancellationToken);
        return TypedResults.Ok(response);
    }

    private static async Task<IResult> GetUserDetails(
        string userId,
        IUserLookupService userLookupService,
        CancellationToken cancellationToken)
    {
        var response = await userLookupService.GetUserDetailsAsync(userId, cancellationToken);
        return TypedResults.Ok(response);
    }

    private static async Task<IResult> CreateUser(
        CreateUserRequest? request,
        IUserLookupService userLookupService,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            throw new ArgumentException("A request body is required.", nameof(request));
        }

        // The cattle API answers 200 whether the account was created or refreshed (LREG-660).
        var response = await userLookupService.CreateUserAsync(request, cancellationToken);
        return TypedResults.Ok(response);
    }
}
