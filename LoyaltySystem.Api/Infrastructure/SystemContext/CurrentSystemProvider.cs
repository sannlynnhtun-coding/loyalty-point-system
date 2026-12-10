using Microsoft.AspNetCore.Http;
using System.Linq;

namespace LoyaltySystem.Api.Infrastructure;

public interface ICurrentSystemProvider
{
    string? SystemId { get; }
}

public class CurrentSystemProvider : ICurrentSystemProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentSystemProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public string? SystemId
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            if (context == null) return null;

            if (context.Request.Headers.TryGetValue("x-system-id", out var systemId))
            {
                return systemId.FirstOrDefault();
            }

            return null;
        }
    }
}
