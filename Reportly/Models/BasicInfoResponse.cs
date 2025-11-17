namespace Reportly.Models;

public class BasicInfoResponse
{
    public int TemplatesCount { get; set; }
    public int MaxTemplates { get; set; }
    public int ReportsCount { get; set; }
    public int MaxReports { get; set; }
    public DateTime SubscriptionEnds { get; set; }
    public string ApiKey { get; set; }
    public bool IsTrial { get; set; }
    public bool PaymentsOk { get; set; }
}
