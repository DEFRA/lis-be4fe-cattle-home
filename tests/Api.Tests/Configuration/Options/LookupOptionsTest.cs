// <copyright file="LookupOptionsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration.Options;

using Defra.Livestock.Be4Fe.Api.Configuration.Options;

public sealed class LookupOptionsTest
{
    [Fact]
    public void LookupOptionsShouldExposeExpectedConfigurationSections()
    {
        CattleLookupOptions.SectionName.ShouldBe("CattleLookups");
        EarTagLookupOptions.SectionName.ShouldBe("EarTagLookups");
        HoldingLookupOptions.SectionName.ShouldBe("HoldingLookups");
    }

    [Fact]
    public void LookupOptionsShouldInitializeIndependentCircuitBreakers()
    {
        // Arrange
        var cattleOptions = new CattleLookupOptions();
        var earTagOptions = new EarTagLookupOptions();
        var holdingOptions = new HoldingLookupOptions();

        // Act & Assert
        cattleOptions.CircuitBreakers.ShouldNotBeNull();
        earTagOptions.CircuitBreakers.ShouldNotBeNull();
        holdingOptions.CircuitBreakers.ShouldNotBeNull();
        cattleOptions.CircuitBreakers.ShouldNotBeSameAs(earTagOptions.CircuitBreakers);
        cattleOptions.CircuitBreakers.ShouldNotBeSameAs(holdingOptions.CircuitBreakers);
        earTagOptions.CircuitBreakers.ShouldNotBeSameAs(holdingOptions.CircuitBreakers);
    }
}
