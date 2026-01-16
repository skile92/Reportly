using Reportly.Models;

namespace Reportly.Services;

public interface IPaymentService
{
    Task SaveSubscriptionAsync(string subscriptionId);
    Task SaveYearlySubscriptionAsync(string subscriptionId);
    Task<bool> IsLastPaymentSuccessAsync(string subscriptionId);
    Task<SubscriptionDetailsResponse> GetSubscriptionDetailsAsync(string subscriptionId);
    Task EnterLicenceKeyAsync(string licenceKey);
}
