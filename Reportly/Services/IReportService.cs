using Reportly.Models;

namespace Reportly.Services;

public interface IReportService
{
    Task<byte[]> GetAsync(GetReportRequest request);
    Task<byte[]> GetAsync(GetReportsRequest request);
}
