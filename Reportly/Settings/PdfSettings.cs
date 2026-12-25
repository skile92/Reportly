namespace Reportly.Settings;

public class PdfSettings
{
    /// <summary>
    /// Keeps Chrome's sandbox on. Turn it off only if Chrome can't start with it on your server.
    /// </summary>
    public bool ChromeSandbox { get; set; } = true;
}
