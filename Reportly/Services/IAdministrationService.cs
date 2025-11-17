using Reportly.Models;

namespace Reportly.Services;

public interface IAdministrationService
{
    Task<BasicInfoResponse> GetBasicInfoAsync();
    Task<List<TemplateResponse>> GetTemplatesAsync();
    Task AddTemplateAsync(CreateTemplateCommand command);
    Task<byte[]> DownloadTemplateAsync(int id);
    Task UploadTemplateAsync(Stream stream, string name);
    Task DeleteTemplateAsync(int id);
    Task GenerateApiKeyAsync();
}
