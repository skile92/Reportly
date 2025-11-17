namespace Reportly.Models;

public class GetReportsRequest
{
    public required string TemplateName { get; set; }
    public required List<object> TemplateData { get; set; }
}
