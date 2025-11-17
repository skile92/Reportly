using PuppeteerSharp;
using PuppeteerSharp.Media;

namespace Reportly.Services;

public class PdfConverter : IPdfConverter
{
    private IBrowser _browser;

    public async Task Initialize()
    {
        await new BrowserFetcher().DownloadAsync();

        // Launch headless browser
        _browser = await Puppeteer.LaunchAsync(new LaunchOptions
        {
            Headless = true,
            Args = ["--no-sandbox", "--disable-setuid-sandbox"]
        });
    }

    public async Task<byte[]> ConvertAsync(string content)
    {
        var page = await _browser.NewPageAsync();

        await page.SetContentAsync(content);

        var pdfBytes = await page.PdfDataAsync(new PdfOptions
        {
            Format = PaperFormat.A4,
            PrintBackground = true
        });

        await page.CloseAsync();

        return pdfBytes;
    }
}
