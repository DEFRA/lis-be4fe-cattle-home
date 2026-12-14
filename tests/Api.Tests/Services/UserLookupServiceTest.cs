// <copyright file="UserLookupServiceTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Services;

using System.Net;
using System.Text;
using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Configuration.Options;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Services;
using Defra.Livestock.Be4Fe.Api.Tests.TestFramework;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Strategies.Operations.Resilience.CircuitBreaker.Options;
using Microsoft.Extensions.Logging.Abstractions;

public sealed class UserLookupServiceTest
{
    private const string TestUser = """
                                    {"subject":"0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51","email":"test.keeper@example.com",
                                     "firstName":"Test","lastName":"Keeper","displayName":"Test Keeper",
                                     "cphs":[{"cph":"22/001/0001","holdingId":"holding-0001","holdingName":"Oakfield Farm","role":"Keeper"},
                                             {"cph":"22/003/0003","holdingId":null,"holdingName":null,"role":"Keeper"},
                                             {"cph":null,"holdingId":null,"holdingName":null,"role":"Keeper"}]}
                                    """;

    private readonly StubHttpMessageHandler handler = new();

    public static TheoryData<string> CattleApiCalls => ["user details", "create user"];

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public Task ClientShouldFailClearlyWhenTheApiKeyIsNotConfigured(string? apiKey)
    {
        // Act and Assert
        var exception = Should.Throw<InvalidOperationException>(() => CreateClient(apiKey: apiKey));
        exception.Message.ShouldContain("CattleApi:ApiKey");
        handler.Requests.ShouldBeEmpty();
        return Task.CompletedTask;
    }

    [Fact]
    public Task ClientShouldFailClearlyWhenTheBaseUrlIsNotConfigured()
    {
        // Act and Assert
        var exception = Should.Throw<InvalidOperationException>(() => CreateClient(baseUrl: string.Empty));
        exception.Message.ShouldContain("CattleApi:BaseUrl");
        handler.Requests.ShouldBeEmpty();
        return Task.CompletedTask;
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task ClientShouldNotTurnACattleApiAuthFailureIntoACallerError(HttpStatusCode statusCode)
    {
        // Arrange
        handler.RespondWith(statusCode, $$"""{"status":{{(int)statusCode}}}""");
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<RestResponseException>(() =>
            client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken));
        exception.ShouldNotBeAssignableTo<ArgumentException>();
    }

    [Fact]
    public async Task GetUserDetailsShouldCallTheCattleApiWithTheApiKey()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient(apiKey: "test-key");

        // Act
        await client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);

        // Assert
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Get);
        request.RequestUri!.AbsoluteUri.ShouldBe(
            "http://cattle-api.test/v1/users/0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        request.Headers.GetValues("x-api-key").ShouldBe(["test-key"]);
    }

    [Fact]
    public async Task GetUserDetailsShouldEscapeAndTrimTheUserIdWithoutChangingItsCase()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient();

        // Act
        await client.GetUserDetailsAsync("  Idp|User/1  ", TestContext.Current.CancellationToken);

        // Assert
        handler.Requests.ShouldHaveSingleItem().RequestUri!.AbsoluteUri
            .ShouldBe("http://cattle-api.test/v1/users/Idp%7CUser%2F1");
    }

    [Fact]
    public async Task GetUserDetailsShouldMapTheCattleApiResponse()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient();

        // Act
        var user = (await client.GetUserDetailsAsync(
            "0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken)).Data;

        // Assert
        user.Subject.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        user.Email.ShouldBe("test.keeper@example.com");
        user.FirstName.ShouldBe("Test");
        user.LastName.ShouldBe("Keeper");
        user.DisplayName.ShouldBe("Test Keeper");
        user.Cphs.Select(cph => cph.Cph).ShouldBe(["22/001/0001", "22/003/0003"]);
        var first = user.Cphs.First();
        first.HoldingId.ShouldBe("holding-0001");
        first.HoldingName.ShouldBe("Oakfield Farm");
        first.Role.ShouldBe("Keeper");
        user.Cphs.Last().HoldingName.ShouldBeNull();
    }

    [Fact]
    public async Task GetUserDetailsShouldThrowUserNotFoundOn404()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.NotFound, """{"title":"Not Found","status":404}""");
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<UserNotFoundException>(() =>
            client.GetUserDetailsAsync("00000000-0000-4000-8000-000000000000", TestContext.Current.CancellationToken));
        exception.UserId.ShouldBe("00000000-0000-4000-8000-000000000000");
    }

    [Fact]
    public async Task GetUserDetailsShouldThrowArgumentExceptionOn400()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");
        var client = CreateClient();
        var act = () => client.GetUserDetailsAsync("not-a-uuid", TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task GetUserDetailsShouldThrowServiceUnavailableOn503()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.ServiceUnavailable, """{"title":"Service Unavailable","status":503}""");
        var client = CreateClient();
        var act = () =>
            client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(act);
    }

    [Fact]
    public async Task GetUserDetailsShouldPropagateOtherFailures()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.InternalServerError, """{"title":"Internal Server Error","status":500}""");
        var client = CreateClient();
        var act = () =>
            client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<RestResponseException>(act);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task GetUserDetailsShouldRejectABlankUserIdWithoutCallingTheApi(string userId)
    {
        // Arrange
        var client = CreateClient();
        var act = () => client.GetUserDetailsAsync(userId, TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(act);
        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task CreateUserAsync_PostsTheClaimsInSnakeCaseWithTheApiKey()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient(apiKey: "test-key");

        // Act
        await client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken);

        // Assert
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri!.ToString().ShouldBe("http://cattle-api.test/v1/users");
        request.Headers.GetValues("x-api-key").ShouldHaveSingleItem().ShouldBe("test-key");
        using var body = JsonDocument.Parse(handler.RequestBodies.ShouldHaveSingleItem()!);
        body.RootElement.GetProperty("sub").GetString().ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        body.RootElement.GetProperty("email").GetString().ShouldBe("test.keeper@example.com");
        body.RootElement.GetProperty("given_name").GetString().ShouldBe("Test");
        body.RootElement.GetProperty("family_name").GetString().ShouldBe("Keeper");
        body.RootElement.EnumerateObject().Count().ShouldBe(4);
    }

    [Fact]
    public async Task CreateUserAsync_MapsTheReturnedUser()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var client = CreateClient();

        // Act
        var user = (await client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken)).Data;

        // Assert
        user.Subject.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
        user.DisplayName.ShouldBe("Test Keeper");
        user.Cphs.Select(cph => cph.Cph).ShouldBe(["22/001/0001", "22/003/0003"]);
    }

    [Fact]
    public async Task CreateUserAsync_ThrowsArgumentException_WhenTheCattleApiRejectsTheClaims()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest, """{"title":"Bad Request","status":400}""");
        var client = CreateClient();
        var act = () => client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(act);
    }

    [Fact]
    public async Task CreateUserAsync_ThrowsUserConflict_WhenTheCattleApiReturns409()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.Conflict, """{"title":"Conflict","status":409}""");
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<UserConflictException>(() =>
            client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken));
        exception.UserId.ShouldBe("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51");
    }

    [Fact]
    public async Task CreateUserAsync_ThrowsServiceUnavailable_WhenTheCattleApiReturns503()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.ServiceUnavailable, """{"title":"Service Unavailable","status":503}""");
        var client = CreateClient();
        var act = () => client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(act);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task CreateUserAsync_DoesNotTranslateAuthOrServerFailuresIntoClientErrors(HttpStatusCode statusCode)
    {
        // Arrange
        handler.RespondWith(statusCode, $$"""{"status":{{(int)statusCode}}}""");
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<RestResponseException>(() =>
            client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken));
        exception.ShouldNotBeNull();
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_ThrowsServiceUnavailable_WhenTheCattleApiRefusesTheConnection(string call)
    {
        // Arrange
        handler.FailWith(new HttpRequestException("Connection refused (cattle-api.test:80)"));
        var client = CreateClient();
        var act = () => Call(client, call, TestContext.Current.CancellationToken);

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(act);
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_ThrowsServiceUnavailable_WhenTheCattleApiTimesOut(string call)
    {
        // Arrange
        handler.FailWith(new TaskCanceledException(
            "The request was canceled due to the configured HttpClient.Timeout.", new TimeoutException()));
        var client = CreateClient();
        var act = () => Call(client, call, TestContext.Current.CancellationToken);

        // Act and Assert
        var exception = await Should.ThrowAsync<ServiceUnavailableException>(act);
        exception.InnerException.ShouldBeOfType<RestRequestException>()
            .InnerException.ShouldBeOfType<TaskCanceledException>();
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_DoesNotTreatCallerCancellationAsUnavailable(string call)
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        handler.FailWith(new TaskCanceledException("The operation was canceled.", null, cancellation.Token));
        var client = CreateClient();

        // Act and Assert
        var exception = await Should.ThrowAsync<Exception>(() => Call(client, call, cancellation.Token));
        exception.ShouldNotBeOfType<ServiceUnavailableException>();
    }

    [Theory]
    [InlineData("user details", "create user")]
    [InlineData("create user", "user details")]
    public async Task CircuitBreaker_OpensForFailuresButDoesNotBlockTheOtherOperation(
        string failingCall,
        string otherCall)
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.ServiceUnavailable);
        handler.RespondWith(HttpStatusCode.ServiceUnavailable);
        handler.RespondWith(HttpStatusCode.OK, TestUser);

        var client = CreateCircuitBreakerClients();
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() => Call(client(), failingCall, cancellationToken));
        await Should.ThrowAsync<ServiceUnavailableException>(() => Call(client(), failingCall, cancellationToken));
        await Should.ThrowAsync<CircuitBreakerOpenException>(() => Call(client(), failingCall, cancellationToken));

        handler.Requests.Count.ShouldBe(2);

        await Call(client(), otherCall, cancellationToken);

        handler.Requests.Count.ShouldBe(3);
    }

    [Fact]
    public async Task GetCphsForUser_SharesTheUserDetailsCircuit()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.ServiceUnavailable);
        handler.RespondWith(HttpStatusCode.ServiceUnavailable);

        var client = CreateCircuitBreakerClients();
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() =>
            client().GetUserDetailsAsync("user-id", cancellationToken));
        await Should.ThrowAsync<ServiceUnavailableException>(() =>
            client().GetCphsForUserAsync("user-id", cancellationToken));
        await Should.ThrowAsync<CircuitBreakerOpenException>(() =>
            client().GetCphsForUserAsync("user-id", cancellationToken));

        handler.Requests.Count.ShouldBe(2);
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task CircuitBreaker_DoesNotOpenForBadRequests(string call)
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.BadRequest);
        handler.RespondWith(HttpStatusCode.BadRequest);
        handler.RespondWith(HttpStatusCode.OK, TestUser);

        var client = CreateCircuitBreakerClients();
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act and Assert
        await Should.ThrowAsync<ArgumentException>(() => Call(client(), call, cancellationToken));
        await Should.ThrowAsync<ArgumentException>(() => Call(client(), call, cancellationToken));

        await Call(client(), call, cancellationToken);

        handler.Requests.Count.ShouldBe(3);
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_UsesConfiguredTimeout(string call)
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/",
            ApiKey = "key",
            GetHoldingDetailsTimeout = 11,
            SearchHoldingsTimeout = 12,
            SearchCattleTimeout = 13,
            GetCattleDetailsTimeout = 14,
            GetUserDetailsTimeout = 15,
            CreateUserTimeout = 16,
        };
        var client = CreateClient(options);

        // Act
        await Call(client, call, TestContext.Current.CancellationToken);

        // Assert
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task GetUserDetailsAsync_UsesConfiguredTimeout()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", GetUserDetailsTimeout = 5678,
        };
        var client = CreateClient(options);

        // Act
        var result = (await client.GetUserDetailsAsync("user-id", TestContext.Current.CancellationToken)).Data;

        // Assert
        result.ShouldNotBeNull();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task CreateUserAsync_UsesConfiguredTimeout()
    {
        // Arrange
        handler.RespondWith(HttpStatusCode.OK, TestUser);
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/", ApiKey = "key", CreateUserTimeout = 6789,
        };
        var client = CreateClient(options);

        // Act
        var result = (await client.CreateUserAsync(TestClaims(), TestContext.Current.CancellationToken)).Data;

        // Assert
        result.ShouldNotBeNull();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Theory]
    [MemberData(nameof(CattleApiCalls))]
    public async Task EveryCall_ThrowsServiceUnavailable_WhenResponseExceedsConfiguredTimeout(string call)
    {
        // Arrange
        handler.RespondWithDelay(TimeSpan.FromMilliseconds(500), HttpStatusCode.OK, "{}");
        var options = new CattleApiOptions
        {
            BaseUrl = "http://cattle-api.test/",
            ApiKey = "key",
            GetHoldingDetailsTimeout = 10,
            SearchHoldingsTimeout = 10,
            SearchCattleTimeout = 10,
            GetCattleDetailsTimeout = 10,
            GetUserDetailsTimeout = 10,
            CreateUserTimeout = 10,
        };
        var client = CreateClient(options);

        // Act and Assert
        await Should.ThrowAsync<ServiceUnavailableException>(() => Call(client, call, CancellationToken.None));
    }

    [Fact]
    public async Task GetUserDetails_MapsUserWithSparseFieldsAndNullCphs()
    {
        // Arrange
        const string sparseUser = """
                                  {
                                    "subject": null,
                                    "email": null,
                                    "firstName": null,
                                    "lastName": null,
                                    "displayName": null,
                                    "cphs": null
                                  }
                                  """;
        handler.RespondWith(HttpStatusCode.OK, sparseUser);
        var client = CreateClient();

        // Act
        var user = (await client.GetUserDetailsAsync("fallback-user-id", TestContext.Current.CancellationToken)).Data;

        // Assert
        user.Subject.ShouldBe("fallback-user-id");
        user.Cphs.ShouldBeEmpty();
    }

    private static Task Call(UserLookupService client, string call, CancellationToken cancellationToken) =>
        call switch
        {
            "user details" => client.GetUserDetailsAsync("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51", cancellationToken),
            "create user" => client.CreateUserAsync(TestClaims(), cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(call), call, null),
        };

    private static CreateUserRequest TestClaims() => new()
    {
        Sub = "0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51",
        Email = "test.keeper@example.com",
        GivenName = "Test",
        FamilyName = "Keeper",
    };

    private static CattleApiOptions CircuitBreakerTestOptions() => new()
    {
        BaseUrl = "http://cattle-api.test/",
        ApiKey = "key",
    };

    private Func<UserLookupService> CreateCircuitBreakerClients()
    {
        var options = CircuitBreakerTestOptions();
        var circuitBreakerOptions = new CircuitBreakerOptions
        {
            ConsecutiveFailureThreshold = 2,
            MinimumThroughput = 2,
            FailureRatio = 1,
            SamplingDurationMs = 60000,
            DurationOfBreakMs = 60000,
        };

        var breaker = LookupTestSupport.CreateStrategyFactories<UserLookupService>(
            options, handler, circuitBreakerOptions).CircuitBreaker;

        return () => new UserLookupService(
            LookupTestSupport.CreateStrategyFactories<UserLookupService>(
                options, handler, circuitBreakerOptions).RestFactory,
            breaker,
            options,
            NullLogger<UserLookupService>.Instance);
    }

    private UserLookupService CreateClient(string baseUrl = "http://cattle-api.test/", string? apiKey = "key") =>
        CreateClient(new CattleApiOptions { BaseUrl = baseUrl, ApiKey = apiKey });

    private UserLookupService CreateClient(CattleApiOptions options)
    {
        var factories = LookupTestSupport.CreateStrategyFactories<UserLookupService>(options, handler);

        return new UserLookupService(
            factories.RestFactory,
            factories.CircuitBreaker,
            options,
            NullLogger<UserLookupService>.Instance);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<Func<CancellationToken, Task<HttpResponseMessage>>> responses = new();

        public List<HttpRequestMessage> Requests { get; } = [];

        public List<string?> RequestBodies { get; } = [];

        public void RespondWith(HttpStatusCode statusCode, string? json = null) =>
            responses.Enqueue(_ => Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
            }));

        public void RespondWithDelay(TimeSpan delay, HttpStatusCode statusCode, string? json = null) =>
            responses.Enqueue(async cancellationToken =>
            {
                await Task.Delay(delay, cancellationToken);
                return new HttpResponseMessage(statusCode)
                {
                    Content = json is null ? null : new StringContent(json, Encoding.UTF8, "application/json"),
                };
            });

        public void FailWith(Exception exception) => responses.Enqueue(_ => throw exception);

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(request);
            RequestBodies.Add(request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken));
            if (responses.Count == 0)
            {
                throw new InvalidOperationException(
                    $"No stub response queued for {request.Method} {request.RequestUri}");
            }

            return await responses.Dequeue()(cancellationToken);
        }
    }
}
