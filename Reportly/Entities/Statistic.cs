namespace Reportly.Entities;

public class Statistic
{
    public int Id { get; set; }
    public string UserId { get; set; }
    public string TemplateName { get; set; }
    public int Count { get; set; }
    public string Period { get; set; }
}
