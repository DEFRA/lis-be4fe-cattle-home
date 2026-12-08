// <copyright file="UserLookupService.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Services;

using Defra.Livestock.Be4Fe.Api.Configuration;
using Defra.Livestock.Be4Fe.Api.Constants;
using Defra.Livestock.Be4Fe.Api.Exceptions;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Requests;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;
using Defra.Livestock.Be4Fe.Api.Models.Requests;
using Defra.Livestock.Be4Fe.Api.Models.Responses;
using Defra.Livestock.Sdk.Core.Exceptions;
using Defra.Livestock.Sdk.Strategies.Exceptions;
using Defra.Livestock.Sdk.Strategies.Operations;

/// <inheritdoc />
public sealed partial class UserLookupService : IUserLookupService
{
    private readonly IRestStrategyFactory<UserLookupService> restStrategyFactory;
    private readonly ICircuitBreakerStrategyFactory<UserLookupService> circuitBreakerStrategyFactory;
    private readonly CattleApiOptions options;
    private readonly ILogger<UserLookupService> logger;

    public UserLookupService(
        IRestStrategyFactory<UserLookupService> restStrategyFactory,
        ICircuitBreakerStrategyFactory<UserLookupService> circuitBreakerStrategyFactory,
        CattleApiOptions options,
        ILogger<UserLookupService> logger)
    {
        this.restStrategyFactory = restStrategyFactory;
        this.circuitBreakerStrategyFactory = circuitBreakerStrategyFactory;
        this.options = options;
        this.logger = logger;
    }

    public async Task<CachedLookupResponse<UserDetails>> GetUserDetailsAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        const string actionDescription = "Get user details";

        var trimmedUserId = userId.Trim();

        UserDetails details;

        try
        {
            details = await circuitBreakerStrategyFactory
                .BuildCircuitBreakerStrategy()
                .WithCircuitKey("get-user-account-from-cattle-api")
                .WithCancellationToken(cancellationToken)
                .WithAction(async ct => await restStrategyFactory
                    .BuildRestStrategy()
                    .WithActionDescription(actionDescription)
                    .WithResourceUrl($"{CattleApiConstants.ApiVersion}/users/{Uri.EscapeDataString(trimmedUserId)}")
                    .WithCancellationToken(ct)
                    .WithTimeout(options.GetUserDetailsTimeout)
                    .WithGet()
                    .ExecuteAndTransform<CattleApiUserDetails, UserDetails>(user => ToUserDetails(trimmedUserId, user)))
                .Execute<UserDetails>();

            LogRetrievedUserDetails(details.Cphs.Count);
        }
        catch (RestRequestException ex) when (ex.IsUnreachable(cancellationToken))
        {
            LogCattleApiUnreachable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }
        catch (RestResponseException ex) when (ex.IsNotFound())
        {
            LogUserNotFound();

            throw new UserNotFoundException(trimmedUserId);
        }
        catch (RestResponseException ex) when (ex.IsBadRequest())
        {
            throw new ArgumentException("The cattle API rejected the user id.", nameof(userId), ex);
        }
        catch (RestResponseException ex) when (ex.IsServiceUnavailable())
        {
            LogCattleApiUnavailable(actionDescription);

            throw new ServiceUnavailableException(
                "The user account service is temporarily unavailable, try again later.", ex);
        }

        return new CachedLookupResponse<UserDetails>
        {
            Source = LookupSources.CattleApi, CachedUntilUtc = null, Data = details,
        };
    }

    public async Task<CachedLookupResponse<UserDetails>> CreateUserAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        const string actionDescription = "Create user";

        var subject = request.Sub?.Trim() ?? string.Empty;
        var payload = new CattleApiCreateUserRequest(request.Sub, request.Email, request.GivenName, request.FamilyName);

        UserDetails details;

        try
        {
            details = await circuitBreakerStrategyFactory
                .BuildCircuitBreakerStrategy()
                .WithCircuitKey("ensure-user-account-in-cattle-api")
                .WithCancellationToken(cancellationToken)
                .WithAction(async ct => await restStrategyFactory.BuildRestStrategy()
                    .WithActionDescription(actionDescription)
                    .WithResourceUrl($"{CattleApiConstants.ApiVersion}/users")
                    .WithCancellationToken(ct)
                    .WithTimeout(options.CreateUserTimeout)
                    .WithPost()
                    .WithPayload(payload)
                    .ExecuteAndTransform<CattleApiUserDetails, UserDetails>(user => ToUserDetails(subject, user)))
                .Execute<UserDetails>();

            LogCreatedUser(details.Cphs.Count);
        }
        catch (RestRequestException ex) when (ex.IsUnreachable(cancellationToken))
        {
            LogCattleApiUnreachable(actionDescription, ex);

            throw new ServiceUnavailableException(CattleApiConstants.Unavailable, ex);
        }
        catch (RestResponseException ex) when (ex.IsBadRequest())
        {
            throw new ArgumentException("The cattle API rejected the user account claims.", nameof(request), ex);
        }
        catch (RestResponseException ex) when (ex.IsConflict())
        {
            LogUserConflict();

            throw new UserConflictException(subject);
        }
        catch (RestResponseException ex) when (ex.IsServiceUnavailable())
        {
            LogCattleApiUnavailable(actionDescription);

            throw new ServiceUnavailableException(
                "The user account service is temporarily unavailable, try again later.", ex);
        }

        return new CachedLookupResponse<UserDetails>
        {
            Source = LookupSources.CattleApi, CachedUntilUtc = null, Data = details,
        };
    }

    public async Task<CachedLookupResponse<List<UserHolding>>> GetCphsForUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var details = (await GetUserDetailsAsync(userId, cancellationToken)).Data;

        LogRetrievedCphsForUser(details.Cphs.Count);

        return new CachedLookupResponse<List<UserHolding>>
        {
            Source = LookupSources.CattleApi, CachedUntilUtc = null, Data = [.. details.Cphs],
        };
    }

    private static UserDetails ToUserDetails(string requestedUserId, CattleApiUserDetails user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new UserDetails
        {
            Subject = string.IsNullOrWhiteSpace(user.Subject) ? requestedUserId : user.Subject,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            DisplayName = user.DisplayName,
            Cphs =
            [
                .. (user.Cphs ?? []).Where(cph => !string.IsNullOrWhiteSpace(cph.Cph)).Select(cph => new UserHolding
                {
                    Cph = cph.Cph!, HoldingId = cph.HoldingId, HoldingName = cph.HoldingName, Role = cph.Role,
                }),
            ],
        };
    }
}
