using Microsoft.Extensions.Options;
using PuppeteerSharp;
using PuppeteerSharp.Media;
using Reportly.Settings;

namespace Reportly.Services;

public class PdfConverter : IPdfConverter
{
    private readonly PdfSettings _settings;
    private IBrowser _browser;

    public PdfConverter(IOptions<PdfSettings> options)
    {
        _settings = options.Value;
    }

    public async Task Initialize()
    {
        await new BrowserFetcher().DownloadAsync();

        // Templates come from users, so Chrome must not open any address, including private ones.
        // Images still work when they are embedded in the template as data URIs.
        var args = new List<string> { "--host-resolver-rules=\"MAP * ~NOTFOUND\"" };

        if (!_settings.ChromeSandbox)
            args.AddRange(["--no-sandbox", "--disable-setuid-sandbox"]);

        // Launch headless browser
        _browser = await Puppeteer.LaunchAsync(new LaunchOptions
        {
            Headless = true,
            Args = args.ToArray()
        });
    }

    public async Task<byte[]> ConvertAsync(string content)
    {
        await using var page = await _browser.NewPageAsync();

        await page.SetJavaScriptEnabledAsync(false);
        await page.SetContentAsync(content);

        var pdfBytes = await page.PdfDataAsync(new PdfOptions
        {
            Format = PaperFormat.A4,
            PrintBackground = true
        });

        return pdfBytes;
    }
}
