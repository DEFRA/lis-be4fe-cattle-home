// <copyright file="Program.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api;

using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Endpoints.Cattle;
using Defra.Livestock.Be4Fe.Api.Endpoints.Cphs;
using Defra.Livestock.Be4Fe.Api.Endpoints.Health;
using Defra.Livestock.Be4Fe.Api.Endpoints.Users;
using Defra.Livestock.Be4Fe.Api.MetaData;
using Defra.Livestock.Be4Fe.Api.Middleware;
using Defra.Livestock.Be4Fe.Api.Repositories.Caching;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Utils;
using Defra.Livestock.Be4Fe.Api.Utils.Logging;
using Defra.Livestock.Be4Fe.Api.Utils.Mongo;
using Defra.Livestock.Sdk.Strategies;
using Defra.Livestock.Sdk.Strategies.Operations.Http.Rest.Client;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using Serilog;
using ApiExceptionHandler = Defra.Livestock.Be4Fe.Api.Middleware.ApiExceptionHandler;

public class Program
{
    protected Program()
    {
    }

    public static async Task Main(string[] args)
    {
        var app = CreateWebApplication(args);
        await app.RunAsync();
    }

    [ExcludeFromCodeCoverage]
    private static WebApplication CreateWebApplication(string[] args)
    {
        // CreateBuilder already loads appsettings.json, appsettings.{Environment}.json, environment variables and the
        // command line, in that order.
        var builder = WebApplication.CreateBuilder(args);

        ConfigureBuilder(builder, builder.Configuration);

        var app = builder.Build();
        return SetupApplication(app);
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureBuilder(
        WebApplicationBuilder builder,
        IConfigurationRoot configuration)
    {
        // Configure logging to use the CDP Platform standards.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddHealthChecks();
        builder.Host.UseSerilog(CdpLogging.Configuration);
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddStrategyFramework();
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
            options.SerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseLower;
        });

        var services = builder.Services;

        // Trust material must be loaded before anything creates outbound connections.
        services.LoadCustomTrustStoreFromEnvironment();

        services.AddValidation();

        // Calls from the cattle-home UI: an API key for now, AWS STS later (LREG-560).
        services.AddServiceToServiceAuthentication(configuration);

        // Require x-cdp-request-id on every /api endpoint (Correlation ID standard) and propagate it downstream.
        services.AddTransient<CorrelationIdMiddlewareHandler>();
        ConfigureHeaderPropagation(services, configuration);
        ConfigureExternalDependencies(services, configuration);
        ConfigureMongo(services, configuration);
        ConfigureOpenApi(services);
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureHeaderPropagation(IServiceCollection services, IConfiguration configuration)
    {
        var traceHeader = configuration.GetValue<string>("TraceHeader");

        services.AddHeaderPropagation(options =>
        {
            if (!string.IsNullOrWhiteSpace(traceHeader))
            {
                options.Headers.Add(traceHeader);
            }
        });
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureExternalDependencies(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        services.AddOptions<CachingOptions>()
            .Bind(configuration.GetRequiredSection(CachingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Cattle API options are validated when first used, so the service boots (and answers /health)
        // before the base URL and API key are configured.
        services.AddOptions<CattleApiOptions>()
            .Bind(configuration.GetRequiredSection(CattleApiOptions.SectionName));
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<CattleApiOptions>>().Value);

        // Strategies SDK REST client, registered before the factory so it carries header propagation
        // (x-cdp-request-id) to the cattle API.
        services.AddHttpClient<IRestHttpClient, RestHttpClient>().AddHeaderPropagation();
        services.AddRestStrategyFactory<CattleLookupService>();
        services.AddRestStrategyFactory<HoldingLookupService>();
        services.AddRestStrategyFactory<UserLookupService>();

        services.AddSingleton<IExternalDataCacheRepository, MongoExternalDataCacheRepository>();
        services.AddSingleton<ICachedDataService, CachedDataService>();

        // Scoped, not singleton: it now depends on the scoped cattle API REST client.
        services.AddScoped<IUserLookupService, UserLookupService>();
        services.AddScoped<IHoldingLookupService, HoldingLookupService>();

        // Scoped, not singleton: it now depends on the scoped cattle API REST client.
        services.AddScoped<ICattleLookupService, CattleLookupService>();
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureMongo(IServiceCollection services, IConfiguration configuration)
    {
        MongoExtensions.Register();
        MongoConventions.Register();

        services
            .AddOptions<MongoOptions>()
            .Bind(configuration.GetRequiredSection("Mongo"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IMongoDbClientFactory, MongoDbClientFactory>();
    }

    [ExcludeFromCodeCoverage]
    private static void ConfigureOpenApi(IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Cattle Home API",
                    Version = "v1",
                    Description = "BE4FE API surface for the cattle-home Node application, including cached CPH, cattle list, and cattle detail lookups.",
                };

                return Task.CompletedTask;
            });
            options.AddApiKeySecurity();
            options.AddCorrelationIdHeader();
        });
    }

    [ExcludeFromCodeCoverage]
    private static WebApplication SetupApplication(WebApplication app)
    {
        app.UseCdpRequestLogging();
        app.UseHeaderPropagation();
        app.UseExceptionHandler();
        app.UseRouting();
        app.UseMiddleware<CorrelationIdMiddlewareHandler>();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapOpenApi("/openapi/{documentName}.json").WithMetadata(new IgnoreCorrelationIdCheck());
        app.MapScalarApiReference().WithMetadata(new IgnoreCorrelationIdCheck());
        app.MapGet("/openapi", () => Results.Redirect("/openapi/v1.json"))
            .ExcludeFromDescription()
            .WithMetadata(new IgnoreCorrelationIdCheck());

        // Every /api endpoint requires AuthPolicies.ServiceToService and x-cdp-request-id; health and OpenAPI stay
        // anonymous and need no correlation header.
        app.UseHealthEndpoints();
        app.UseCattleEndpoints();
        app.UseCphEndpoints();
        app.UseUserEndpoints();

        return app;
    }
}
