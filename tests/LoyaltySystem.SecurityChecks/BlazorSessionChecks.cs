using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using LoyaltySystem.App.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

internal static class BlazorSessionChecks
{
    public static async Task Run(Action<bool, string> check)
    {
        #region Set up a validated request and a session endpoint that denies the permission

        const string token = "validated-token";
        const string permission = "accounts.GetAccounts";

        using var endpoint = new SessionEndpoint();
        using var http = new HttpClient(endpoint)
        {
            BaseAddress = new Uri("http://localhost/")
        };

        var request = new DefaultHttpContext();
        var requestSession = new AdminMeResponse
        {
            Permissions = [permission]
        };

        request.Features.Set(new RequestAdminSession(token, requestSession));

        var accessor = new HttpContextAccessor
        {
            HttpContext = request
        };

        var api = new AuthenticationApiClient(new LoyaltySystem.App.Infrastructure.Http.LoyaltyApiTransport(http, accessor));
        var handler = new PermissionAuthorizationHandler(api);
        var requirement = new PermissionRequirement(permission);

        #endregion

        #region Verify that only the same request and token reuse the validated session

        try
        {
            var sameRequest = await Authorize(handler, requirement, token, request);
            check(sameRequest && endpoint.Calls.Count == 0, "Blazor reuses a validated session for the same HTTP request and token");

            var differentToken = await Authorize(handler, requirement, "other-token", request);
            check(!differentToken && endpoint.Calls.SequenceEqual(["other-token"]), "Blazor fetches a fresh session for a different token");

            var nextRequest = await Authorize(handler, requirement, token, new DefaultHttpContext());
            check(!nextRequest && endpoint.Calls.SequenceEqual(["other-token", token]), "Blazor does not share the cached session across requests");

            var interactive = await Authorize(handler, requirement, token, resource: null);
            check(!interactive && endpoint.Calls.SequenceEqual(["other-token", token, token]),
                "Interactive authorization fetches current grants even with an ambient HTTP context");
        }
        finally
        {
            accessor.HttpContext = null;
        }

        #endregion
    }

    private static async Task<bool> Authorize(
        PermissionAuthorizationHandler handler,
        PermissionRequirement requirement,
        string token,
        object? resource)
    {
        #region Evaluate the policy for the supplied token and resource

        var identity = new ClaimsIdentity([new Claim("admin_token", token)], "test");
        var context = new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(identity), resource);

        await handler.HandleAsync(context);

        return context.HasSucceeded;

        #endregion
    }

    private sealed class SessionEndpoint : HttpMessageHandler
    {
        public List<string?> Calls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            #region Return the current grants after revocation

            Calls.Add(request.Headers.Authorization?.Parameter);
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new AdminMeResponse())
            };

            return Task.FromResult(response);

            #endregion
        }
    }
}
