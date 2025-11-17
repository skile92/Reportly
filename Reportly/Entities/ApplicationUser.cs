namespace Reportly.Entities;

public class ApplicationUser
{
    public int Id { get; set; }
    public string UserId { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public string ApiKey { get; set; }
    public DateTime ValidUntil { get; set; }
    public DateTime RenewedAt { get; set; }
    public int ReportCount { get; set; }
    public bool IsTrial { get; set; }
    public bool PaymentFailed { get; set; }
}
