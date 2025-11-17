namespace Reportly.Services;

public interface IPdfConverter
{
    Task<byte[]> ConvertAsync(string content);
    Task Initialize();
}
