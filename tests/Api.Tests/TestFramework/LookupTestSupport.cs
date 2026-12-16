// <copyright file="LookupTestSupport.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.TestFramework;

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Models.Repositories.Caching;
using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Be4Fe.Api.Repositories.Caching;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Core.Middleware.Headers;
using Defra.Livestock.Sdk.Strategies.Operations;
using Defra.Livestock.Sdk.Strategies.Operations.Http.Rest.Client;
using Defra.Livestock.Sdk.Strategies.Operations.Resilience.CircuitBreaker.Options;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

public abstract class LookupTestSupport
{
    protected static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public static (IRestStrategyFactory<T> RestFactory, ICircuitBreakerStrategyFactory<T> CircuitBreaker)
        CreateStrategyFactories<T>(
            CattleApiOptions options,
            HttpMessageHandler handler,
            CircuitBreakerOptions? circuitBreakerOptions = null)
        where T : class
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddSingleton(Options.Create(options));
        AddLookupOptions<T>(services, WithTestThreshold(circuitBreakerOptions ?? new CircuitBreakerOptions()));
        services.ConfigureStrategies();
        services.AddSingleton<IRestHttpClient>(
            new RestHttpClient(
                new HttpClient(handler),
                NullLogger<RestHttpClient>.Instance));

        var provider = services.BuildServiceProvider();

        return (provider.GetRequiredService<IRestStrategyFactory<T>>(),
            provider.GetRequiredService<ICircuitBreakerStrategyFactory<T>>());
    }

    protected static StringContent ClaimsBody(string sub) => new(
        $$"""{"sub":"{{sub}}","email":"contact@test.com","given_name":"FirstName","family_name":"LastName"}""",
        System.Text.Encoding.UTF8,
        "application/json");

    protected static ICachedDataService CreateCachedDataService() => new CachedDataService(
        new InMemoryExternalDataCacheRepository(),
        Options.Create(new CachingOptions { DurationMinutes = 5 }),
        TimeProvider.System,
        NullLogger<CachedDataService>.Instance);

    private static CircuitBreakerOptions WithTestThreshold(CircuitBreakerOptions options) =>
        options.ConsecutiveFailureThreshold is > 0 || options.FailureRatio is > 0
            ? options
            : new CircuitBreakerOptions { ConsecutiveFailureThreshold = 5 };

    private static void AddLookupOptions<T>(IServiceCollection services, CircuitBreakerOptions circuitBreakers)
        where T : class
    {
        if (typeof(T) == typeof(CattleLookupService))
        {
            services.AddSingleton(Options.Create(new CattleLookupOptions { CircuitBreakers = circuitBreakers }));
        }
        else if (typeof(T) == typeof(HoldingLookupService) || typeof(T) == typeof(UserLookupService))
        {
            services.AddSingleton(Options.Create(new HoldingLookupOptions { CircuitBreakers = circuitBreakers }));
        }
        else if (typeof(T) == typeof(EarTagLookupService))
        {
            services.AddSingleton(Options.Create(new EarTagLookupOptions { CircuitBreakers = circuitBreakers }));
        }
        else
        {
            throw new InvalidOperationException(
                $"No lookup options are registered for service '{typeof(T).Name}'.");
        }
    }

    protected sealed class LookupTestFactory : WebApplicationFactory<Program>
    {
        private const string TestApiKey = "test-api-key";

        public LookupResponseFixture HoldingClient { get; } = new();

        public HttpClient CreateAuthenticatedClient()
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Add(RequestHeaderNames.ApiKey, TestApiKey);
            client.DefaultRequestHeaders.Add(RequestHeaderNames.CdpRequestId, "corr-lookup-test");
            return client;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting($"{ApiKeyAuthenticationOptions.SectionName}:Keys:0", TestApiKey);
            builder.UseSetting("CattleApi:BaseUrl", "http://cattle-api.test/");
            builder.UseSetting("CattleApi:ApiKey", "test-cattle-api-key");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IExternalDataCacheRepository>();

                services.AddSingleton<IExternalDataCacheRepository, InMemoryExternalDataCacheRepository>();
                services.AddHttpClient<IRestHttpClient, RestHttpClient>()
                    .ConfigurePrimaryHttpMessageHandler(() => new LookupHttpHandler(HoldingClient));
            });
        }
    }

    private sealed class LookupHttpHandler(LookupResponseFixture fixture) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            var requestBody = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            fixture.RecordRequest(request.Method, uri, requestBody);
            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(Uri.UnescapeDataString).ToArray();
            var query = QueryHelpers.ParseQuery(uri.Query);

            try
            {
                object result;
                if (request.Method == HttpMethod.Post && segments.SequenceEqual(["v1", "users"]))
                {
                    var claims =
                        await request.Content!.ReadFromJsonAsync<CreateUserRequest>(
                            SerializerOptions,
                            cancellationToken);
                    result = await fixture.CreateUserAsync(claims!, cancellationToken);
                }
                else if (segments is [_, "holdings", _, _, _, "ear-tags"])
                {
                    result = await fixture.GetEarTagsForHoldingAsync(
                        string.Join("/", segments.Skip(2).Take(3)),
                        query.GetValueOrDefault("status").FirstOrDefault(),
                        cancellationToken);
                }
                else if (segments is [_, "ear-tags", _])
                {
                    result = await fixture.GetEarTagAsync(segments[2], cancellationToken);
                }
                else if (segments.Length == 3 && segments[1] == "users")
                {
                    result = await fixture.GetUserDetailsAsync(segments[2], cancellationToken);
                }
                else if (segments is [_, "holdings"])
                {
                    result = await fixture.SearchHoldingsAsync(
                        new HoldingSearchQuery(
                            query.GetValueOrDefault("Search").FirstOrDefault(),
                            int.TryParse(query.GetValueOrDefault("Page").FirstOrDefault(), out var page) ? page : null,
#pragma warning disable SA1118
                            int.TryParse(query.GetValueOrDefault("PageSize").FirstOrDefault(), out var pageSize)
                                ? pageSize
                                : null,
#pragma warning restore SA1118
                            query.GetValueOrDefault("Sort").FirstOrDefault(),
                            query.GetValueOrDefault("Order").FirstOrDefault()),
                        cancellationToken);
                }
                else if (segments is [_, "holdings", _, _, _, ..])
                {
                    var cph = string.Join("/", segments.Skip(2).Take(3));
                    if (segments is [_, _, _, _, _, "cattle"])
                    {
                        var cattle = await fixture.SearchCattleAsync(
                            cph,
                            new CattleSearchQuery(
                                query.GetValueOrDefault("earTag").FirstOrDefault(),
                                query.GetValueOrDefault("breed").FirstOrDefault(),
                                query.GetValueOrDefault("sex").FirstOrDefault()),
                            cancellationToken);
                        result = cattle.Select(item => new
                        {
                            EarTag = item.Eartag,
                            DateBirth = item.DateOfBirth,
                            item.DateOnCph,
                            item.Sex,
                            item.Breed,
                            item.BreedCode,
                            item.BreedName,
                            item.Status,
                        });
                    }
                    else
                    {
                        result = await fixture.GetHoldingDetailsAsync(cph, cancellationToken);
                    }
                }
                else if (segments is [_, "cattle", _])
                {
                    var cattle = await fixture.GetCattleDetailsAsync(segments[2], cancellationToken);
                    result = new
                    {
                        EarTag = cattle.Eartag,
                        cattle.Species,
                        cattle.Sex,
                        DateBirth = cattle.DateOfBirth,
                        cattle.DateRegistered,
                        cattle.DateOnCph,
                        cattle.CurrentLocation,
                        cattle.RegisteredLocation,
                        cattle.DeathLocation,
                        BreedCode = cattle.Breed,
                        cattle.BreedName,
                        cattle.State,
                        cattle.RestrictionStatus,
                        cattle.DamType,
                        GeneticDamEarTag = cattle.GeneticDamTag,
                        SireEarTag = cattle.SireTag,
                    };
                }
                else
                {
                    throw new InvalidOperationException($"Unexpected cattle API request: {request.Method} {uri}");
                }

                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(result) };
            }
            catch (Exception exception) when (exception is UserNotFoundException or HoldingNotFoundException
                                                  or CattleNotFoundException or EarTagNotFoundException)
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }
            catch (ArgumentException)
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest);
            }
            catch (UserConflictException)
            {
                return new HttpResponseMessage(HttpStatusCode.Conflict);
            }
            catch (ServiceUnavailableException)
            {
                return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
            }
        }
    }

#pragma warning disable SA1202
    protected sealed class LookupResponseFixture
#pragma warning restore SA1202
    {
        public string? LastCph { get; private set; }

        public string? LastEarTag { get; private set; }

        public int CattleDetailCallCount { get; private set; }

        public CattleSearchQuery? LastQuery { get; private set; }

        public HoldingSearchQuery? LastHoldingQuery { get; private set; }

        public string? LastUserId { get; private set; }

        public int UserDetailCallCount { get; private set; }

        public CreateUserRequest? LastCreateUserRequest { get; private set; }

        public string? LastCattleApiUri { get; private set; }

        public HttpMethod? LastCattleApiMethod { get; private set; }

        public string? LastCattleApiRequestBody { get; private set; }

        public string? LastEarTagStatus { get; private set; }

        public int EarTagListCallCount { get; private set; }

        public int EarTagDetailCallCount { get; private set; }

        public void RecordRequest(HttpMethod method, Uri uri, string? requestBody)
        {
            LastCattleApiMethod = method;
            LastCattleApiUri = uri.AbsoluteUri;
            LastCattleApiRequestBody = requestBody;
        }

        public Task<List<EarTagSummary>> GetEarTagsForHoldingAsync(
            string cph,
            string? status,
            CancellationToken cancellationToken = default)
        {
            LastCph = cph;
            LastEarTagStatus = status;
            EarTagListCallCount++;

            if (status is not (null or "NEW" or "USED" or "CANCELLED" or "DEAD"))
            {
                throw new ArgumentException("The cattle API rejected the ear-tag status.", nameof(status));
            }

            if (cph.StartsWith("99/", StringComparison.Ordinal))
            {
                throw new HoldingNotFoundException(cph);
            }

            var tags = new List<EarTagSummary>
            {
                new() { Tag = "UK123", Status = "NEW" },
                new() { Tag = "UK124", Status = "USED" },
            };
            return Task.FromResult(status is null ? tags : tags.Where(tag => tag.Status == status).ToList());
        }

        public Task<EarTagDetails> GetEarTagAsync(string tag, CancellationToken cancellationToken = default)
        {
            LastEarTag = tag;
            EarTagDetailCallCount++;

            if (tag.StartsWith("UNKNOWN", StringComparison.Ordinal))
            {
                throw new EarTagNotFoundException(tag);
            }

            if (tag.StartsWith("UNAVAILABLE", StringComparison.Ordinal))
            {
                throw new ServiceUnavailableException("The ear-tag service is temporarily unavailable.");
            }

            return Task.FromResult(CreateEarTagDetails(tag));
        }

        public Task<UserDetails> CreateUserAsync(
            CreateUserRequest request,
            CancellationToken cancellationToken = default)
        {
            LastCreateUserRequest = request;
            var sub = request.Sub ?? string.Empty;

            if (sub.StartsWith("rejected", StringComparison.Ordinal))
            {
                throw new ArgumentException("The cattle API rejected the user account claims.", nameof(request));
            }

            if (sub.StartsWith("conflict", StringComparison.Ordinal))
            {
                throw new UserConflictException(sub);
            }

            if (sub.StartsWith("unavailable", StringComparison.Ordinal))
            {
                throw new ServiceUnavailableException(
                    "The user account service is temporarily unavailable, try again later.",
                    new HttpRequestException());
            }

            return GetUserDetailsAsync(sub, cancellationToken);
        }

        public Task<PaginatedResponse<Holding>> SearchHoldingsAsync(
            HoldingSearchQuery query,
            CancellationToken cancellationToken = default)
        {
            LastHoldingQuery = query;

            if (query.Search == "invalid")
            {
                throw new ArgumentException("The cattle API rejected the holdings search query.", nameof(query));
            }

            return Task.FromResult(new PaginatedResponse<Holding>
            {
                Count = 1,
                TotalCount = 1,
                Page = query.Page ?? 1,
                PageSize = query.PageSize ?? 10,
                TotalPages = 1,
                HasNextPage = false,
                HasPreviousPage = false,
                Items =
                [
                    new Holding
                    {
                        Cph = "22/001/0001",
                        Name = "Oakfield Farm",
                        HoldingType = "AH",
                        Address = ["1 Farm Lane", "Shrewsbury", "SY1 1AA"],
                        KeeperName = "Oakfield Farmer",
                        StartDate = DateTimeOffset.Parse("2020-01-01T00:00:00+00:00", CultureInfo.InvariantCulture),
                        EndDate = null,
                        Active = true,
                    },
                ],
            });
        }

        public Task<UserDetails> GetUserDetailsAsync(string userId, CancellationToken cancellationToken = default)
        {
            LastUserId = userId;
            UserDetailCallCount++;

            if (userId.StartsWith("unknown", StringComparison.Ordinal))
            {
                throw new UserNotFoundException(userId);
            }

            if (userId.StartsWith("rejected", StringComparison.Ordinal))
            {
                throw new ArgumentException($"The cattle API rejected user '{userId}'.", nameof(userId));
            }

            if (userId.StartsWith("unavailable", StringComparison.Ordinal))
            {
                throw new ServiceUnavailableException(
                    "The user account service is temporarily unavailable, try again later.",
                    new HttpRequestException());
            }

            return Task.FromResult(new UserDetails
            {
                Subject = userId,
                Email = "test.keeper@example.com",
                FirstName = "Test",
                LastName = "Keeper",
                DisplayName = "Test Keeper",
                Cphs =
                [
                    new UserHolding
                    {
                        Cph = "22/001/0001", HoldingId = "holding-0001", HoldingName = "Oakfield Farm", Role = "Keeper",
                    },
                ],
            });
        }

        public Task<HoldingDetailed> GetHoldingDetailsAsync(string cph, CancellationToken cancellationToken = default)
        {
            LastCph = cph;

            if (cph.StartsWith("99/", StringComparison.Ordinal))
            {
                throw new HoldingNotFoundException(cph);
            }

            return Task.FromResult(new HoldingDetailed
            {
                Cph = cph,
                Name = "Test Farm",
                HoldingType = "AH",
                Address = ["1 Farm Lane", "Shrewsbury", "SY1 1AA"],
                KeeperName = "Test Keeper",
                StartDate = DateTimeOffset.Parse("2020-01-01T00:00:00+00:00", CultureInfo.InvariantCulture),
                EndDate = null,
                Active = true,
                HerdMarks = [new HoldingMark { Mark = "UK 123456", Species = ["Cattle"] }],
                AllowedSpecies = ["Cattle"],
                Associations =
                [
                    new HoldingAssociation
                    {
                        CustomerNumber = "CN123",
                        Name = "Test Keeper",
                        Roles = [new HoldingRole { Code = "KEEPER", Species = ["Cattle"] }],
                    },
                ],
            });
        }

        public Task<IReadOnlyCollection<CattleSummary>> SearchCattleAsync(
            string cph,
            CattleSearchQuery query,
            CancellationToken cancellationToken = default)
        {
            LastCph = cph;
            LastQuery = query;

            return Task.FromResult<IReadOnlyCollection<CattleSummary>>(
            [
                new CattleSummary
                {
                    CattleId = "UK123",
                    Eartag = "UK123",
                    Breed = "Aberdeen Angus",
                    BreedCode = "AA",
                    BreedName = "Aberdeen Angus",
                    DateOfBirth = new DateOnly(2024, 1, 15),
                    DateOnCph = new DateOnly(2024, 2, 1),
                    Sex = "Female",
                    Status = "Alive",
                },
                new CattleSummary
                {
                    CattleId = "UK124",
                    Eartag = "UK124",
                    Breed = "Hereford",
                    BreedCode = "HE",
                    BreedName = "Hereford",
                    DateOfBirth = new DateOnly(2024, 2, 3),
                    Sex = "Male",
                    Status = "Alive",
                },
            ]);
        }

        public Task<CattleDetails> GetCattleDetailsAsync(string earTag, CancellationToken cancellationToken = default)
        {
            LastEarTag = earTag;
            CattleDetailCallCount++;

            if (earTag.StartsWith("UNKNOWN", StringComparison.Ordinal))
            {
                throw new CattleNotFoundException(earTag);
            }

            return Task.FromResult(new CattleDetails
            {
                CattleId = earTag,
                Eartag = earTag,
                Cph = null,
                Breed = "AA",
                BreedName = "Aberdeen Angus",
                Species = "Cattle",
                Sex = "Female",
                DateOfBirth = new DateOnly(2021, 2, 3),
                DateRegistered = new DateOnly(2021, 2, 7),
                DateOnCph = new DateOnly(2021, 2, 3),
                CurrentLocation = new CattleLocation
                {
                    Identifier = "22/001/0001",
                    SubIdentifier = "sub1",
                    FullIdentifier = "22/001/0001/sub1",
                    Name = "Oakfield Farm",
                    PremisesType = "Agricultural",
                },
                RegisteredLocation = new CattleLocation
                {
                    Identifier = "22/002/0002",
                    SubIdentifier = null,
                    FullIdentifier = "22/002/0002",
                    Name = "Birth Farm",
                    PremisesType = "Agricultural",
                },
                DeathLocation = null,
                State = "Alive",
                RestrictionStatus = "None",
                DamType = "genetic",
                GeneticDamTag = "UK200000000098",
                SireTag = "UK200000000099",
            });
        }

        private static EarTagDetails CreateEarTagDetails(
            string tag,
            string status = "NEW",
            bool isAvailable = true) => new()
            {
                Tag = tag,
                Cph = "22/001/0001",
                Status = status,
                IsAvailable = isAvailable,
                Herd = "Oakfield",
                OrderType = "Primary",
                OrderDate = DateTimeOffset.Parse("2024-01-02T03:04:05+00:00", CultureInfo.InvariantCulture),
                StatusReason = null,
                StatusChangedBy = null,
                ReprintCount = 2,
            };
    }

    private sealed class InMemoryExternalDataCacheRepository : IExternalDataCacheRepository
    {
        private readonly Dictionary<string, (string Json, DateTimeOffset ExpiresAtUtc)> cache = [];

        public Task<CacheLookupResult<T>?> GetAsync<T>(
            string cacheType,
            string cacheKey,
            CancellationToken cancellationToken = default)
        {
            var id = $"{cacheType}:{cacheKey}";

            if (!cache.TryGetValue(id, out var entry) || entry.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                return Task.FromResult<CacheLookupResult<T>?>(null);
            }

            var value = JsonSerializer.Deserialize<T>(
                entry.Json,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            return Task.FromResult<CacheLookupResult<T>?>(new CacheLookupResult<T>
            {
                Value = value!,
                ExpiresAtUtc = entry.ExpiresAtUtc,
            });
        }

        public Task SetAsync<T>(
            string cacheType,
            string cacheKey,
            T value,
            DateTimeOffset expiresAtUtc,
            CancellationToken cancellationToken = default)
        {
            var id = $"{cacheType}:{cacheKey}";
            var json = JsonSerializer.Serialize(value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            cache[id] = (json, expiresAtUtc);
            return Task.CompletedTask;
        }
    }
}
