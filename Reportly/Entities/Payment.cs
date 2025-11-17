namespace Reportly.Entities;

public class Payment
{
    public int Id { get; set; }
    public string UserId { get; set; } 
    public string SubscriptionId { get; set; }
    public bool IsActive { get; set; }
}
