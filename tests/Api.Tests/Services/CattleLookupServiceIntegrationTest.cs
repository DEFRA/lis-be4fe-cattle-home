// <copyright file="CattleLookupServiceIntegrationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Services;

using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;
using Microsoft.AspNetCore.HeaderPropagation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;

public class CattleLookupServiceIntegrationTest : LookupTestSupport
{
    [Fact]
    public async Task CattleLookupServiceShouldNormaliseCphAndUseDefaultSearchQuery()
    {
        // Arrange
        await using var factory = new LookupTestFactory();
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<HeaderPropagationValues>().Headers = new Dictionary<string, StringValues>();
        var service = scope.ServiceProvider.GetRequiredService<ICattleLookupService>();

        // Act
        var result = await service.GetCattleForCphAsync("  ab/123/4567  ", cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        factory.HoldingClient.LastCph.ShouldBe("AB/123/4567");
        factory.HoldingClient.LastQuery.ShouldNotBeNull().IsEmpty.ShouldBeTrue();
        result.Source.ShouldBe("cattle-api");
        result.CachedUntilUtc.ShouldBeNull();
        result.Data.Count.ShouldBe(2);
    }
}
