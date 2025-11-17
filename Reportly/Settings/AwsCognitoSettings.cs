namespace Reportly.Settings;

public class AwsCognitoSettings
{
    public string UserPoolId { get; set; } = string.Empty;
    public string UserPoolClientId { get; set; } = string.Empty;
    public string UserPoolClientSecret { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
}