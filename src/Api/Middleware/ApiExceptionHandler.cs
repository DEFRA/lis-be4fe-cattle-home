// <copyright file="ApiExceptionHandler.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Middleware;

using System.Diagnostics.CodeAnalysis;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Utils.Logging;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Core.Middleware.Headers;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Serilog.Context;

[SuppressMessage(
    "Minor Code Smell",
    "S1075:URIs should not be hardcoded",
    Justification = "Necessary to reference httpstatuses.com")]
public sealed partial class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    private const string Http400BadRequestUrl = "https://httpstatuses.com/400";
    private const string Http400BadRequestDescription = "Bad Request";
    private const string Http403UnauthorizedAccessUrl = "https://httpstatuses.com/403";
    private const string Http403UnauthorizedAccessDescription = "Forbidden";
    private const string Http404NotFoundUrl = "https://httpstatuses.com/404";
    private const string Http404NotFoundDescription = "Not Found";
    private const string Http409ConflictUrl = "https://httpstatuses.com/409";
    private const string Http409ConflictDescription = "Conflict";
    private const string Http500InternalServerErrorUrl = "https://httpstatuses.com/500";
    private const string Http500InternalServerErrorDescription = "Internal Server Error";
    private const string Http503ServiceUnavailableUrl = "https://httpstatuses.com/503";
    private const string Http503ServiceUnavailableDescription = "Service Unavailable";

    private const string UnexpectedErrorDetail = "An unexpected error occurred.";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, type) = exception switch
        {
            BusinessRuleException => (StatusCodes.Status400BadRequest, Http400BadRequestDescription,
                Http400BadRequestUrl),
            ReferenceRuleException => (StatusCodes.Status400BadRequest, Http400BadRequestDescription,
                Http400BadRequestUrl),
            RequestValidationException => (StatusCodes.Status400BadRequest, Http400BadRequestDescription,
                Http400BadRequestUrl),
            ArgumentException => (StatusCodes.Status400BadRequest, Http400BadRequestDescription, Http400BadRequestUrl),

            // A request ASP.NET cannot read or bind. In Development it throws this rather than answering itself, and the
            // exception carries the status it would have used (400, 408, 413, 415).
            BadHttpRequestException badRequest
                => (badRequest.StatusCode, ReasonPhrases.GetReasonPhrase(badRequest.StatusCode),
                    $"https://httpstatuses.com/{badRequest.StatusCode}"),
            UnauthorizedAccessException => (StatusCodes.Status403Forbidden, Http403UnauthorizedAccessDescription,
                Http403UnauthorizedAccessUrl),
            NotFoundException or HoldingNotFoundException or CattleNotFoundException or UserNotFoundException
                or EarTagNotFoundException
                => (StatusCodes.Status404NotFound, Http404NotFoundDescription, Http404NotFoundUrl),
            EntityNotFoundException => (StatusCodes.Status404NotFound, Http404NotFoundDescription, Http404NotFoundUrl),
            ExistenceRuleException => (StatusCodes.Status404NotFound, Http404NotFoundDescription, Http404NotFoundUrl),
            ConflictException or UserConflictException
                => (StatusCodes.Status409Conflict, Http409ConflictDescription, Http409ConflictUrl),
            ConflictRuleException => (StatusCodes.Status409Conflict, Http409ConflictDescription, Http409ConflictUrl),
            ServiceUnavailableException => (StatusCodes.Status503ServiceUnavailable,
                Http503ServiceUnavailableDescription,
                Http503ServiceUnavailableUrl),
            _ => (StatusCodes.Status500InternalServerError, Http500InternalServerErrorDescription,
                Http500InternalServerErrorUrl),
        };

        if (exception.IsCircuitBreakerOpen())
        {
            statusCode = StatusCodes.Status503ServiceUnavailable;
            title = Http503ServiceUnavailableDescription;
            type = Http503ServiceUnavailableUrl;
        }

        // Put useful values into the Serilog LogContext (works with Enrich.FromLogContext()). The correlation
        // middleware's scope has already unwound here, so the ID is read from the header it enforced.
        var correlationId = httpContext.Request.Headers[RequestHeaderNames.CdpRequestId].ToString();

        // The route template, not the raw path: the path can carry the Defra ID subject.
        var path = LoggableRequestPath.For(httpContext);
        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("TraceId", httpContext.TraceIdentifier))
        using (LogContext.PushProperty("Path", path))
        using (LogContext.PushProperty("StatusCode", statusCode))
        {
            if (statusCode >= 500)
            {
                LogUnhandledExceptionWhileProcessingRequestMethodPath(httpContext.Request.Method, path, exception);
            }
            else
            {
                LogRequestFailedWithStatusCodeTitleForMethodPath(
                    statusCode,
                    title,
                    httpContext.Request.Method,
                    path,
                    exception);
            }
        }

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Type = type,

            // An unmapped exception's message can expose internals (configuration keys, host names), so it is only logged.
            Detail = statusCode == StatusCodes.Status500InternalServerError ? UnexpectedErrorDetail : exception.Message,
            Instance = httpContext.Request.Path,
            Extensions = { ["traceId"] = httpContext.TraceIdentifier, ["correlationId"] = correlationId, },
        };

        httpContext.Response.StatusCode = statusCode;

        // The exception handler clears response headers, so echo the correlation ID again.
        if (!string.IsNullOrEmpty(correlationId))
        {
            httpContext.Response.Headers[RequestHeaderNames.CdpRequestId] = correlationId;
        }

        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true; // exception handled
    }
}
