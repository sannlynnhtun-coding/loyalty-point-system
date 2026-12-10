using System.Net;
using System.Security.Claims;
using System.Text;
using LoyaltySystem.App.Infrastructure.Http;
using LoyaltySystem.App.Services;
using Microsoft.AspNetCore.Http;

internal static class FeatureClientChecks
{
    internal static async Task Run(Action<bool, string> check)
    {
        using var handler = new CaptureHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://synthetic.invalid/") };
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("admin_token", "first-token")], "synthetic")) };
        var accessor = new HttpContextAccessor { HttpContext = context };
        var transport = new LoyaltyApiTransport(http, accessor);
        try
        {
            var auth = new AuthenticationApiClient(transport);
            handler.Json = "{\"permissions\":[]}";
            await auth.GetAdminMeAsync("explicit-token");
            check(handler.Authorization == "Bearer explicit-token", "Feature auth client preserves explicit session-token override");
            await auth.LoginAdminAsync(new AdminLoginRequest { Username = "synthetic", Password = "synthetic" });
            check(handler.Authorization is null && handler.Method == HttpMethod.Post && handler.Body.Contains("synthetic"), "Feature login preserves unauthenticated JSON request");
            handler.Json = "[]";
            await new SystemsApiClient(transport).GetSystemsAsync();
            check(handler.Authorization == "Bearer first-token", "Feature client forwards current bearer token");
            context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("admin_token", "next-token")], "synthetic"));
            await new SystemsApiClient(transport).GetSystemsAsync();
            check(handler.Authorization == "Bearer next-token", "Shared transport reads the token per request without caching a user");
            handler.Json = "{\"currentBalance\":42}";
            var balance = await new IntegrationsApiClient(transport).ProcessEventAsync("synthetic-shop", "synthetic-key", new EventProcessRequest { ExternalUserId = "customer", EventKey = "PURCHASE", EventValue = 100 });
            check(balance == 42 && handler.System == "synthetic-shop" && handler.ApiKey == "synthetic-key" && handler.Authorization is null, "Public integration client preserves headers and balance response");
            handler.Status = HttpStatusCode.Forbidden;
            handler.Json = "\"Denied\"";
            var rules = await new PointRulesApiClient(transport).GetRulesAsync();
            check(rules.Count == 0, "Feature rule client preserves empty-list failure behavior");
            var stats = await new DashboardApiClient(transport).GetDashboardStatsAsync();
            check(stats is null, "Feature dashboard client preserves null failure behavior");
            var rejected = false;
            try { await new RewardsApiClient(transport).DeleteRewardAsync(Guid.NewGuid(), "synthetic-shop"); }
            catch (InvalidOperationException error) { rejected = error.Message == "Denied"; }
            check(rejected, "Feature mutation preserves error-content and exception behavior");
        }
        finally { accessor.HttpContext = null; }
    }

    private sealed class CaptureHandler : HttpMessageHandler
    {
        internal string Json = "{}";
        internal HttpStatusCode Status = HttpStatusCode.OK;
        internal HttpMethod? Method;
        internal string? Authorization, System, ApiKey;
        internal string Body = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            Authorization = request.Headers.Authorization?.ToString();
            System = request.Headers.TryGetValues("x-system-id", out var systems) ? systems.Single() : null;
            ApiKey = request.Headers.TryGetValues("x-api-key", out var keys) ? keys.Single() : null;
            Body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(Status) { Content = new StringContent(Json, Encoding.UTF8, "application/json") };
        }
    }
}
