// <copyright file="ExternalDataCacheDocumentTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.Repositories.Caching;

using Defra.Livestock.Be4Fe.Api.Models.Repositories.Caching;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;

public sealed class ExternalDataCacheDocumentTest
{
    [Fact]
    public void ShouldRoundTripIdentityPayloadAndUtcDatesThroughBson()
    {
        // Arrange
        var createdAt = new DateTime(2025, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var expiresAt = new DateTime(2025, 1, 3, 3, 4, 5, DateTimeKind.Utc);

        var document = new ExternalDataCacheDocument
        {
            Id = "cattle:12/345/6789",
            CacheType = "cattle",
            CacheKey = "12/345/6789",
            PayloadJson = "{\"cph\":\"12/345/6789\"}",
            CreatedAtUtc = createdAt,
            ExpiresAtUtc = expiresAt,
        };

        // Act
        var bson = document.ToBsonDocument();
        var restored = BsonSerializer.Deserialize<ExternalDataCacheDocument>(bson);

        // Assert
        bson["_id"].AsString.ShouldBe(document.Id);
        bson["cacheType"].AsString.ShouldBe(document.CacheType);
        bson["cacheKey"].AsString.ShouldBe(document.CacheKey);
        bson["payloadJson"].AsString.ShouldBe(document.PayloadJson);
        bson["createdAtUtc"].AsBsonDateTime.ToUniversalTime().ShouldBe(createdAt);
        bson["expiresAtUtc"].AsBsonDateTime.ToUniversalTime().ShouldBe(expiresAt);

        restored.Id.ShouldBe(document.Id);
        restored.CacheType.ShouldBe(document.CacheType);
        restored.CacheKey.ShouldBe(document.CacheKey);
        restored.PayloadJson.ShouldBe(document.PayloadJson);
        restored.CreatedAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
        restored.CreatedAtUtc.ShouldBe(createdAt);
        restored.ExpiresAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
        restored.ExpiresAtUtc.ShouldBe(expiresAt);
    }
}
