// <copyright file="OpenApiMetadata.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Endpoints.EarTags;

public static class OpenApiMetadata
{
    public const string Tag = "EarTags";

    public static class GetEarTagsForHolding
    {
        public const string Name = "GetEarTagsForHolding";
        public const string Summary = "Gets ear tags issued to a holding.";
        public const string Description = "Returns the ear tags issued to a county/parish/holding number, optionally filtered by status.";
    }

    public static class GetEarTag
    {
        public const string Name = "GetEarTag";
        public const string Summary = "Gets an ear tag.";
        public const string Description = "Returns the ear tag and its current status. Spaces in the tag are ignored and it is not case-sensitive.";
    }
}
