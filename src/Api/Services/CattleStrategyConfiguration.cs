// <copyright file="CattleStrategyConfiguration.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Strategies.Operations;

internal static class CattleStrategyConfiguration
{
    internal const string ApiVersion = "v1";
    internal const string Unavailable = "The cattle API is temporarily unavailable, try again later.";

    internal static void Configure<T>(IRestStrategyFactory<T> factory, CattleApiOptions options, ILogger<T> logger)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            throw new InvalidOperationException(
                $"{CattleApiOptions.SectionName}:BaseUrl must be configured to call the cattle API.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                $"{CattleApiOptions.SectionName}:ApiKey must be configured to call the cattle API.");
        }

        factory.WithDefaultLogger(logger)
            .WithDefaultApiDescription("Cattle API")
            .WithDefaultBaseUrl(options.BaseUrl)
            .WithDefaultJsonSerializerOptions(new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .WithDefaultApiKey(options.ApiKey);
    }

    internal static bool IsUnreachable(RestRequestException exception, CancellationToken cancellationToken) =>
        (exception.InnerException is HttpRequestException or OperationCanceledException) &&
        !cancellationToken.IsCancellationRequested;
}
