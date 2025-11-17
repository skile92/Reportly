namespace Reportly.Models;

public class CreateTemplateCommand
{
    public string TemplateName { get; set; }
    public Stream TemplateContent { get; set; }
}
