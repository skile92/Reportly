using Fluid;
using Fluid.Values;
using Reportly.Infrastructure;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Reportly.Helpers;

/// <summary>
/// Turns a Liquid template and JSON data into HTML.
/// Templates come from users, so they must never be able to run code. Liquid can only read the
/// data passed to it, and the limits below stop a template from using up the server's CPU or memory.
/// </summary>
public static class TemplateRenderer
{
    private const int MaxTemplateLength = 2_000_000;
    private static readonly TimeSpan MaxRenderTime = TimeSpan.FromSeconds(10);

    private static readonly FluidParser Parser = new();

    // No file provider is set, so templates can't include other files.
    private static readonly TemplateOptions Options = new TemplateOptionsBuilder()
        .WithMaxSteps(1_000_000)
        .WithMaxOutputSize(5_000_000)
        .WithMaxCollectionSize(100_000)
        .WithTimeZone(TimeZoneInfo.Utc)
        .Build();

    public static async Task<string> RenderAsync(string template, object templateData)
    {
        if (template.Length > MaxTemplateLength)
            throw new DomainErrorException($"The template is too large. The maximum is {MaxTemplateLength} characters.");

        if (!Parser.TryParse(template, out var parsedTemplate, out var error))
        {
            // The parser adds the whole template after the first line of the error.
            throw new DomainErrorException(error.Split('\n')[0]);
        }

        using var timeout = new CancellationTokenSource(MaxRenderTime);

        var context = new TemplateContext(Options) { CancellationToken = timeout.Token };
        context.SetValue("Model", FluidValue.Create(JsonSerializer.SerializeToNode(templateData), Options));

        return await parsedTemplate.RenderAsync(context, HtmlEncoder.Default);
    }
}
