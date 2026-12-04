// <copyright file="OpenApiMetadata.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Endpoints.Cattle;

public static class OpenApiMetadata
{
    public const string Tag = nameof(Constants.RouteNames.Cattle);

    public static class GetCattleDetails
    {
        public const string Name = "GetCattleDetails";
        public const string Summary = "Gets cattle details for a single animal.";
        public const string Description = "Returns cattle details from the Mongo cache when available, otherwise from the cattle API. 404 when the animal is unknown.";
    }
}
