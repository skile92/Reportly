namespace Reportly.Entities;

public class LicenceKey
{
    public int Id { get; set; }
    public string Key { get; set; }
    public string? UserId { get; set; }
    public bool IsActive { get; set; }
}
