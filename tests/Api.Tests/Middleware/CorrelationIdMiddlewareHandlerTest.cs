// <copyright file="CorrelationIdMiddlewareHandlerTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Middleware;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.MetaData;
using Defra.Livestock.Be4Fe.Api.Middleware;
using Defra.Livestock.Sdk.Core.Middleware.Headers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;

public sealed class CorrelationIdMiddlewareHandlerTest
{
    [Fact]
    public async Task CorrelationIdValidationShouldContinueWhenCheckIsIgnored()
    {
        // Arrange
        var middleware = new CorrelationIdMiddlewareHandler(NullLogger<CorrelationIdMiddlewareHandler>.Instance);
        var context = CreateContext(new IgnoreCorrelationIdCheck());
        var nextCalled = false;

        // Act
        await middleware.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        // Assert
        nextCalled.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\"\"")]
    [InlineData("'  '")]
    public async Task CorrelationIdValidationShouldRejectMissingValues(string? correlationId)
    {
        // Arrange
        var middleware = new CorrelationIdMiddlewareHandler(NullLogger<CorrelationIdMiddlewareHandler>.Instance);
        var context = CreateContext(new object());
        if (correlationId is not null)
        {
            context.Request.Headers[RequestHeaderNames.CdpRequestId] = correlationId;
        }

        // Act
        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
        var payload = await ReadResponseAsync(context);
        payload.GetProperty("error").GetProperty("code").GetString().ShouldBe("missing_header");
    }

    [Fact]
    public async Task CorrelationIdValidationShouldContinueForAValueSurroundedByWhitespace()
    {
        // Arrange
        var middleware = new CorrelationIdMiddlewareHandler(NullLogger<CorrelationIdMiddlewareHandler>.Instance);
        var context = CreateContext(new object());
        context.Request.Headers[RequestHeaderNames.CdpRequestId] = "  correlation-id  ";
        var nextCalled = false;

        // Act
        await middleware.InvokeAsync(context, _ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        // Assert
        nextCalled.ShouldBeTrue();
    }

    [Fact]
    public async Task CorrelationIdValidationShouldRejectMoreThanOneValue()
    {
        // Arrange
        var middleware = new CorrelationIdMiddlewareHandler(NullLogger<CorrelationIdMiddlewareHandler>.Instance);
        var context = CreateContext(new object());
        context.Request.Headers[RequestHeaderNames.CdpRequestId] = new StringValues(["first", "second"]);

        // Act
        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task CorrelationIdValidationShouldSetTheContextAndEchoTheHeader()
    {
        // Arrange
        var middleware = new CorrelationIdMiddlewareHandler(NullLogger<CorrelationIdMiddlewareHandler>.Instance);
        var context = CreateContext(new object());
        context.Request.Headers[RequestHeaderNames.CdpRequestId] = "corr-598";
        string? seen = null;

        // Act
        await middleware.InvokeAsync(context, _ =>
        {
            seen = CorrelationIdContext.Value;
            return Task.CompletedTask;
        });

        // Assert
        seen.ShouldBe("corr-598");
        context.Response.Headers[RequestHeaderNames.CdpRequestId].ToString().ShouldBe("corr-598");
    }

    [Fact]
    public async Task CorrelationIdValidationShouldIgnoreTheLegacyCorrelationHeader()
    {
        // Arrange
        var middleware = new CorrelationIdMiddlewareHandler(NullLogger<CorrelationIdMiddlewareHandler>.Instance);
        var context = CreateContext(new object());
        context.Request.Headers["x-correlation-id"] = "legacy";

        // Act
        await middleware.InvokeAsync(context, _ => Task.CompletedTask);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status400BadRequest);
    }

    [Fact]
    public async Task ValidationMiddlewareShouldPropagateDownstreamExceptions()
    {
        // Arrange
        var middleware = new CorrelationIdMiddlewareHandler(NullLogger<CorrelationIdMiddlewareHandler>.Instance);
        var context = CreateContext(new object());
        context.Request.Headers[RequestHeaderNames.CdpRequestId] = "correlation-id";

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(() =>
            middleware.InvokeAsync(context, _ => throw new InvalidOperationException("failure")));

        exception.Message.ShouldBe("failure");
    }

    private static DefaultHttpContext CreateContext(params object[] metadata)
    {
        var context = new DefaultHttpContext { Response = { Body = new MemoryStream() } };

        if (metadata.Length > 0)
        {
            context.SetEndpoint(
                new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(metadata), "test"));
        }

        return context;
    }

    private static async Task<JsonElement> ReadResponseAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var document = await JsonDocument.ParseAsync(
            context.Response.Body,
            cancellationToken: TestContext.Current.CancellationToken);
        return document.RootElement.Clone();
    }
}
