using Amazon.CognitoIdentityProvider.Model;
using Amazon.Extensions.CognitoAuthentication;

namespace Reportly.Services;

public interface IAccountService
{
    Task<SignUpResponse> RegisterUserAsync(string email, string password);
    Task<AuthFlowResponse> LoginAsync(string email, string password);
    Task ConfirmUserAsync(string email, string confirmationCode);
    Task SaveUserIfNotExistsAsync(string userId, string email);
    Task ResendConfirmationCodeAsync(string email);
}
