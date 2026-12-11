// <copyright file="ApiExceptionHandlerTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Middleware;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Middleware;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Core.Middleware.Headers;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

public sealed class ApiExceptionHandlerTest
{
    public static TheoryData<Exception, int, string> ExceptionCases => new()
    {
        { new NotFoundException("missing"), StatusCodes.Status404NotFound, "Not Found" },
        { new HoldingNotFoundException("22/050/0050"), StatusCodes.Status404NotFound, "Not Found" },
        { new CattleNotFoundException("UK999999999999"), StatusCodes.Status404NotFound, "Not Found" },
        { new EarTagNotFoundException("UK123456789012"), StatusCodes.Status404NotFound, "Not Found" },
        { new UserNotFoundException("unknown-user"), StatusCodes.Status404NotFound, "Not Found" },
        { new ConflictException("duplicate"), StatusCodes.Status409Conflict, "Conflict" },
        {
            new UserConflictException("0b6f2f0e-3c1a-4e8e-9d4b-2f6a1c9e7d51"), StatusCodes.Status409Conflict, "Conflict"
        },
        {
            new ServiceUnavailableException("try again later"), StatusCodes.Status503ServiceUnavailable,
            "Service Unavailable"
        },
        { new BadHttpRequestException("unreadable body"), StatusCodes.Status400BadRequest, "Bad Request" },
        {
            new BadHttpRequestException("too slow", StatusCodes.Status408RequestTimeout),
            StatusCodes.Status408RequestTimeout, "Request Timeout"
        },
        {
            new BadHttpRequestException("too large", StatusCodes.Status413PayloadTooLarge),
            StatusCodes.Status413PayloadTooLarge, "Payload Too Large"
        },
        {
            new BadHttpRequestException("wrong type", StatusCodes.Status415UnsupportedMediaType),
            StatusCodes.Status415UnsupportedMediaType, "Unsupported Media Type"
        },
        { new BusinessRuleException("invalid"), StatusCodes.Status400BadRequest, "Bad Request" },
        { new ReferenceRuleException("invalid reference"), StatusCodes.Status400BadRequest, "Bad Request" },
        { new RequestValidationException("invalid request"), StatusCodes.Status400BadRequest, "Bad Request" },
        { new ArgumentException("bad argument"), StatusCodes.Status400BadRequest, "Bad Request" },
        { new UnauthorizedAccessException("denied"), StatusCodes.Status403Forbidden, "Forbidden" },
        { new EntityNotFoundException("missing entity"), StatusCodes.Status404NotFound, "Not Found" },
        { new ExistenceRuleException("missing entity"), StatusCodes.Status404NotFound, "Not Found" },
        { new ConflictRuleException("conflict"), StatusCodes.Status409Conflict, "Conflict" },
        { new CircuitBreakerOpenException("open"), StatusCodes.Status503ServiceUnavailable, "Service Unavailable" },
        {
            new InvalidOperationException("wrapper", new CircuitBreakerOpenException("open")),
            StatusCodes.Status503ServiceUnavailable, "Service Unavailable"
        },
        {
            new ArgumentException(
                "outer",
                new InvalidOperationException("wrapper", new CircuitBreakerOpenException("open"))),
            StatusCodes.Status503ServiceUnavailable, "Service Unavailable"
        },
        {
            new InvalidOperationException("wrapper", new Exception("not a circuit breaker")),
            StatusCodes.Status500InternalServerError, "Internal Server Error"
        },
        { new InvalidOperationException("failure"), StatusCodes.Status500InternalServerError, "Internal Server Error" },
    };

    [Theory]
    [MemberData(nameof(ExceptionCases))]
    public async Task ShouldMapExceptionsToProblemDetails(Exception exception, int expectedStatus, string expectedTitle)
    {
        // Arrange
        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance);
        var context = new DefaultHttpContext();

        context.Request.Method = HttpMethods.Get;
        context.Request.Path = "/api/test";
        context.TraceIdentifier = "trace-123";
        context.Response.Body = new MemoryStream();

        // Act
        var handled = await handler.TryHandleAsync(context, exception, TestContext.Current.CancellationToken);

        // Assert
        handled.ShouldBeTrue();

        context.Response.StatusCode.ShouldBe(expectedStatus);
        context.Response.Body.Position = 0;

        using var document = await JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);

        var problem = document.RootElement;

        problem.GetProperty("status").GetInt32().ShouldBe(expectedStatus);
        problem.GetProperty("title").GetString().ShouldBe(expectedTitle);
        problem.GetProperty("type").GetString().ShouldBe($"https://httpstatuses.com/{expectedStatus}");
        problem.GetProperty("detail").GetString().ShouldBe(
            expectedStatus == StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred."
                : exception.Message);
        problem.GetProperty("instance").GetString().ShouldBe("/api/test");
        problem.GetProperty("traceId").GetString().ShouldBe("trace-123");
    }

    [Fact]
    public async Task ShouldReturnAndEchoTheCorrelationId()
    {
        // Arrange
        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance);
        var context = new DefaultHttpContext();

        context.Request.Headers[RequestHeaderNames.CdpRequestId] = "corr-598";
        context.Response.Body = new MemoryStream();

        // Act
        await handler.TryHandleAsync(context, new NotFoundException("missing"), TestContext.Current.CancellationToken);

        // Assert
        context.Response.Headers[RequestHeaderNames.CdpRequestId].ToString().ShouldBe("corr-598");
        context.Response.Body.Position = 0;

        using var document = await JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);

        document.RootElement.GetProperty("correlationId").GetString().ShouldBe("corr-598");
    }
}
