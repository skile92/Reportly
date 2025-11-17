using Microsoft.AspNetCore.Mvc;
using Reportly.Infrastructure;
using Reportly.Models;
using Reportly.Services;

namespace Reportly.Controllers;

[ApiController]
public class ReportController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpPost]
    [ApiKey]
    [Route("/api/Report")]
    public async Task<FileContentResult> GetAsync([FromBody] GetReportRequest request)
    {
        var result = await _reportService.GetAsync(request);

        return File(result, "application/pdf", "Report.pdf");
    }

    [HttpPost]
    [ApiKey]
    [Route("/api/Reports")]
    public async Task<FileContentResult> GetAsync([FromBody] GetReportsRequest request)
    {
        var result = await _reportService.GetAsync(request);

        return File(result, "application/pdf", "Report.pdf");
    }
}
