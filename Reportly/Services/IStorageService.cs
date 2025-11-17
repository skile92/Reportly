namespace Reportly.Services;

public interface IStorageService
{
    Task<string> GetContentAsync(string key);
    Task AddContentAsync(string key, Stream content);
    Task<byte[]> GetAsync(string key);
    Task DeleteAsync(string key);
}
