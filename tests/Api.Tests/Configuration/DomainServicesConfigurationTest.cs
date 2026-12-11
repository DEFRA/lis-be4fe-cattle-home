// <copyright file="DomainServicesConfigurationTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Configuration;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Services;
using Microsoft.Extensions.DependencyInjection;

public sealed class DomainServicesConfigurationTest
{
    [Fact]
    public void ConfigureDomainServicesShouldRegisterScopedServicesAndReturnServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.ConfigureDomainServices();

        // Assert
        result.ShouldBeSameAs(services);
        services.Count.ShouldBe(4);

        AssertScopedRegistration<ICattleLookupService, CattleLookupService>(services);
        AssertScopedRegistration<IUserLookupService, UserLookupService>(services);
        AssertScopedRegistration<IEarTagLookupService, EarTagLookupService>(services);
        AssertScopedRegistration<IHoldingLookupService, HoldingLookupService>(services);
    }

    private static void AssertScopedRegistration<TService, TImplementation>(IServiceCollection services)
    {
        var descriptor = services.Single(service => service.ServiceType == typeof(TService));

        descriptor.Lifetime.ShouldBe(ServiceLifetime.Scoped);
        descriptor.ImplementationType.ShouldBe(typeof(TImplementation));
    }
}
