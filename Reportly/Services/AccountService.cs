using Amazon.CognitoIdentityProvider;
using Amazon.CognitoIdentityProvider.Model;
using Amazon.Extensions.CognitoAuthentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Reportly.Entities;
using Reportly.Helpers;
using Reportly.Persistance;
using Reportly.Settings;

namespace Reportly.Services;

public class AccountService : IAccountService
{
    private readonly AwsCognitoSettings _cognitoSettings;
    private readonly IAmazonCognitoIdentityProvider _provider;
    private readonly CognitoUserPool _userPool;
    private readonly ReportlyDbContext _context;

    public AccountService(ReportlyDbContext context, IOptions<AwsCognitoSettings> options)
    {
        _context = context;
        _cognitoSettings = options.Value;
        _provider = new AmazonCognitoIdentityProviderClient(Amazon.RegionEndpoint.GetBySystemName(_cognitoSettings.Region));
        _userPool = new CognitoUserPool(_cognitoSettings.UserPoolId, _cognitoSettings.UserPoolClientId, _provider);
    }

    public async Task ConfirmUserAsync(string email, string confirmationCode)
    {
        var secretHash = CryptographyHelper.GenerateSecretHash(email, _cognitoSettings.UserPoolClientId, _cognitoSettings.UserPoolClientSecret);

        var request = new ConfirmSignUpRequest
        {
            ClientId = _cognitoSettings.UserPoolClientId,
            Username = email,
            ConfirmationCode = confirmationCode,
            SecretHash = secretHash
        };

        var response = await _provider.ConfirmSignUpAsync(request);
    }

    public async Task ResendConfirmationCodeAsync(string email)
    {
        var secretHash = CryptographyHelper.GenerateSecretHash(email, _cognitoSettings.UserPoolClientId, _cognitoSettings.UserPoolClientSecret);

        var request = new ResendConfirmationCodeRequest
        {
            ClientId = _cognitoSettings.UserPoolClientId,
            SecretHash = secretHash,
            Username = email
        };

        await _provider.ResendConfirmationCodeAsync(request);
    }

    public async Task<AuthFlowResponse> LoginAsync(string email, string password)
    {
        var user = new CognitoUser(email, _cognitoSettings.UserPoolClientId, _userPool, _provider, _cognitoSettings.UserPoolClientSecret);
        var authRequest = new InitiateSrpAuthRequest { Password = password };

        var authResponse = await user.StartWithSrpAuthAsync(authRequest);

        return authResponse;
    }

    public async Task<SignUpResponse> RegisterUserAsync(string email, string password)
    {
        var secretHash = CryptographyHelper.GenerateSecretHash(email, _cognitoSettings.UserPoolClientId, _cognitoSettings.UserPoolClientSecret);

        var signUpRequest = new SignUpRequest
        {
            ClientId = _cognitoSettings.UserPoolClientId,
            SecretHash = secretHash,
            Username = email,
            Password = password,
            UserAttributes = new List<AttributeType>
            {
                new AttributeType { Name = "email", Value = email }
            }
        };

        var response = await _provider.SignUpAsync(signUpRequest);

        return response;
    }

    public async Task SaveUserIfNotExistsAsync(string userId, string email)
    {
        var appUser = await _context.ApplicationUsers.Where(x => x.UserId == userId)
            .FirstOrDefaultAsync();

        if (appUser != null)
            return;

        appUser = new ApplicationUser
        {
            UserId = userId,
            Email = email,
            Name = email,
            ApiKey = Guid.NewGuid().ToString(),
            RenewedAt = DateTime.UtcNow,
            ReportCount = 0,
            ValidUntil = DateTime.UtcNow.AddDays(10),
            IsTrial = true,
            PaymentFailed = false
        };

        await _context.ApplicationUsers.AddAsync(appUser);

        await _context.SaveChangesAsync();
    }
}
