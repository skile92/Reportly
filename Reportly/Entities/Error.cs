namespace Reportly.Entities;

public class Error
{
    public int Id { get; set; }
    public string UserId { get; set; }
    public string TemplateName { get; set; }
    public string Message { get; set; }
    public string StackTrace { get; set; }
}
