namespace Reportly.Infrastructure;

public interface IUserAccessor
{
    Task<User> GetAsync();
    string GetCurrentUserId();
    string GetCurrentApiKey();
}
