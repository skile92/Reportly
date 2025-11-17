namespace Reportly.Models;

public class SubscriptionDetailsResponse
{
    public string SubscriptionId { get; set; }
    public string Status { get; set; }
    public DateTime LastPaymentTime { get; set; }
    public DateTime NextBillingTime { get; set; }
    public int FailedPaymentsCount { get; set; }
}
