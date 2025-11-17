namespace Reportly.Models;

public class GetReportRequest
{
    public required string TemplateName { get; set; }
    public required object TemplateData { get; set; }
}
