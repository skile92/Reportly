using System.Security.Claims;

namespace Reportly.Infrastructure;

public class UserAccessor : IUserAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<User> GetAsync()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return Task.FromResult<User>(null);

        var id = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return Task.FromResult(new User
        {
            Id = 1
        });
    }

    public string GetCurrentUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return null;

        return user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    public string GetCurrentApiKey()
    {
        var headers = _httpContextAccessor.HttpContext?.Request?.Headers;
        if (headers == null || !headers.TryGetValue("Authorization", out var apiKey))
            return null;
        return apiKey;
    }
}