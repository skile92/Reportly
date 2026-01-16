using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Reportly.Infrastructure;
using Reportly.Models;
using Reportly.Persistance;
using Reportly.Settings;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Reportly.Services;

public class PaymentService : IPaymentService
{
    private readonly ReportlyDbContext _context;
    private readonly IUserAccessor _userAccessor;
    private readonly HttpClient _httpClient;
    private readonly PaymentSettings _settings;

    public PaymentService(ReportlyDbContext context, IUserAccessor userAccessor, IOptions<PaymentSettings> options)
    {
        _context = context;
        _userAccessor = userAccessor;
        _settings = options.Value;

        _httpClient = new HttpClient();
    }

    public async Task EnterLicenceKeyAsync(string licenceKey)
    {
        var key = await _context.LicenceKeys
            .FirstOrDefaultAsync(x => x.Key == licenceKey && x.IsActive && x.UserId == null);

        if(key == null)
            throw new DomainErrorException("Invalid licence key.");

        var userId = _userAccessor.GetCurrentUserId();

        var user = await _context.ApplicationUsers
            .FirstAsync(u => u.UserId == userId);

        user.IsTrial = false;
        user.ValidUntil = DateTime.UtcNow.AddYears(1);
        user.PaymentFailed = false;
        user.ReportCount = 0;
        user.RenewedAt = DateTime.UtcNow;

        key.UserId = userId;

        await _context.SaveChangesAsync();
    }

    public async Task SaveSubscriptionAsync(string subscriptionId)
    {
        var userId = _userAccessor.GetCurrentUserId();

        var user = await _context.ApplicationUsers
            .FirstAsync(u => u.UserId == userId);

        user.IsTrial = false;
        user.ValidUntil = DateTime.UtcNow.AddMonths(1);
        user.RenewedAt = DateTime.UtcNow;
        user.PaymentFailed = false;
        user.ReportCount = 0;

        var payment = new Entities.Payment
        {
            UserId = userId,
            SubscriptionId = subscriptionId,
            IsActive = true
        };

        await _context.Payments.AddAsync(payment);

        await _context.SaveChangesAsync();
    }

    public async Task SaveYearlySubscriptionAsync(string subscriptionId)
    {
        var userId = _userAccessor.GetCurrentUserId();

        var user = await _context.ApplicationUsers
            .FirstAsync(u => u.UserId == userId);

        user.IsTrial = false;
        user.ValidUntil = DateTime.UtcNow.AddYears(1);
        user.RenewedAt = DateTime.UtcNow;
        user.PaymentFailed = false;
        user.ReportCount = 0;

        var payment = new Entities.Payment
        {
            UserId = userId,
            SubscriptionId = subscriptionId,
            IsActive = true
        };

        await _context.Payments.AddAsync(payment);

        await _context.SaveChangesAsync();
    }

    public async Task<SubscriptionDetailsResponse> GetSubscriptionDetailsAsync(string subscriptionId)
    {
        var token = await GetAccessTokenAsync();
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.GetAsync($"{_settings.BaseUrl}/v1/billing/subscriptions/{subscriptionId}");
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(content).RootElement;

        var status = json.GetProperty("status").GetString();
        var billingInfo = json.GetProperty("billing_info");

        var lastPaymentTime = billingInfo.GetProperty("last_payment").GetProperty("time").GetDateTime();
        var nextBillingTime = billingInfo.GetProperty("next_billing_time").GetDateTime();
        var failedPayments = billingInfo.GetProperty("failed_payments_count").GetInt32();

        return new SubscriptionDetailsResponse
        {
            SubscriptionId = subscriptionId,
            Status = status,
            LastPaymentTime = lastPaymentTime,
            NextBillingTime = nextBillingTime,
            FailedPaymentsCount = failedPayments
        };
    }

    public async Task<bool> IsLastPaymentSuccessAsync(string subscriptionId)
    {
        var token = await GetAccessTokenAsync();
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _httpClient.GetAsync($"{_settings.BaseUrl}/v1/billing/subscriptions/{subscriptionId}");
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        var status = root.GetProperty("status").GetString();

        var isActive = status == "ACTIVE";

        var lastPaymentFailed = false;
        if (root.TryGetProperty("last_payment", out JsonElement lastPayment))
        {
            if (lastPayment.TryGetProperty("status", out JsonElement paymentStatus))
            {
                lastPaymentFailed = paymentStatus.GetString() == "FAILED";
            }
        }

        return isActive && !lastPaymentFailed;
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var byteArray = System.Text.Encoding.UTF8.GetBytes($"{_settings.ClientId}:{_settings.ClientSecret}");
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

        var requestBody = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("grant_type", "client_credentials")
        });

        var response = await _httpClient.PostAsync($"{_settings.BaseUrl}/v1/oauth2/token", requestBody);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var token = doc.RootElement.GetProperty("access_token").GetString();

        return token;
    }
}
