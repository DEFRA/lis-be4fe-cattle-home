// <copyright file="EarTagsEndpoints.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Endpoints.EarTags;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Constants;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Services;

public static class EarTagsEndpoints
{
    public static IEndpointRouteBuilder UseEarTagEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api")
            .RequireServiceToServiceAuthorization()
            .WithTags(OpenApiMetadata.Tag);

        group.MapGet(RouteNames.CountyParishHoldings + "/{county}/{parish}/{holding}/ear-tags", GetEarTagsForHolding)
            .WithName(OpenApiMetadata.GetEarTagsForHolding.Name)
            .WithSummary(OpenApiMetadata.GetEarTagsForHolding.Summary)
            .WithDescription(OpenApiMetadata.GetEarTagsForHolding.Description)
            .Produces<CachedLookupResponse<List<EarTagSummary>>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet(RouteNames.EarTags + "/{tag}", GetEarTag)
            .WithName(OpenApiMetadata.GetEarTag.Name)
            .WithSummary(OpenApiMetadata.GetEarTag.Summary)
            .WithDescription(OpenApiMetadata.GetEarTag.Description)
            .Produces<CachedLookupResponse<EarTagDetails>>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<IResult> GetEarTagsForHolding(
        string county,
        string parish,
        string holding,
        string? status,
        IEarTagLookupService earTagService,
        CancellationToken cancellationToken)
    {
        var response = await earTagService.GetEarTagsForHoldingAsync(
            $"{county}/{parish}/{holding}", status, cancellationToken);

        return TypedResults.Ok(response);
    }

    private static async Task<IResult> GetEarTag(
        string tag,
        IEarTagLookupService earTagService,
        CancellationToken cancellationToken)
    {
        var response = await earTagService.GetEarTagAsync(tag, cancellationToken);

        return TypedResults.Ok(response);
    }
}
