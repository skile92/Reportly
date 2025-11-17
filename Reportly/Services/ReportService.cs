using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using RazorLight;
using Reportly.Entities;
using Reportly.Infrastructure;
using Reportly.Models;
using Reportly.Persistance;
using System.Text;

namespace Reportly.Services;

public class ReportService : IReportService
{
    private readonly IStorageService _storageService;
    private readonly IPdfConverter _pdfConverter;
    private readonly ReportlyDbContext _context;
    private readonly IUserAccessor _userAccessor;
    private readonly RazorLightEngine _engine;
    private int MaxReportNumber = 1000; //TODO: move this to settings
    private int MaxNumberOfPages = 25; //TODO: move this to settings

    public ReportService(IStorageService storageService, IPdfConverter pdfConverter, ReportlyDbContext context, IUserAccessor userAccessor)
    {
        _storageService = storageService;
        _pdfConverter = pdfConverter;
        _context = context;
        _userAccessor = userAccessor;

        _engine = new RazorLightEngineBuilder()
            .UseMemoryCachingProvider()
            .Build();
    }

    public async Task<byte[]> GetAsync(GetReportsRequest request)
    {
        if(request.TemplateData.Count > MaxNumberOfPages)
            throw new DomainErrorException($"You have exceeded the maximum number of pages allowed per report. The maximum is {MaxNumberOfPages} pages.");

        var apiKey = _userAccessor.GetCurrentApiKey();
        var user = await _context.ApplicationUsers
            .FirstOrDefaultAsync(u => u.ApiKey == apiKey);

        if(user == null)
            throw new DomainErrorException("User not found.");

        if (user.ReportCount > MaxReportNumber)
            throw new DomainErrorException("You have reached the maximum number of reports allowed. Upgrade your subscription to proceed.");

        var key = $"{user.UserId}/{request.TemplateName}.cshtml";
        var htmlTemplate = await _storageService.GetContentAsync(key);

        var builtHtml = new StringBuilder();

        foreach (var templateData in request.TemplateData)
        {
            var dataModel = JsonConvert.DeserializeObject<dynamic>(templateData.ToString() ?? "");

            var singleHtml = string.Empty;
            try
            {
                singleHtml = await _engine.CompileRenderStringAsync(request.TemplateName, htmlTemplate, dataModel);
            }
            catch (Exception ex)
            {
                throw new DomainErrorException("Template compiling error. " + ex.Message);
            }

            builtHtml.Append(singleHtml);
            builtHtml.Append(GetNewLine());
        }

        builtHtml.Remove(builtHtml.Length - GetNewLine().Length, GetNewLine().Length);

        var pdfResult = Array.Empty<byte>();
        
        try
        {
            pdfResult = await _pdfConverter.ConvertAsync(builtHtml.ToString());
        }
        catch (Exception ex)
        {
            throw new DomainErrorException("PDF conversion error. " + ex.Message);
        }

        try
        {
            var period = DateTime.UtcNow.ToString("yyMM");

            var statistic = await _context.Statistics
            .Where(x => x.UserId == user.UserId && x.TemplateName == request.TemplateName && x.Period == period)
            .FirstOrDefaultAsync();

            if (statistic == null)
            {
                statistic = new Statistic
                {
                    UserId = user.UserId,
                    TemplateName = request.TemplateName,
                    Count = request.TemplateData.Count,
                    Period = period
                };

                await _context.Statistics.AddAsync(statistic);
            }
            else
            {
                statistic.Count = statistic.Count + request.TemplateData.Count;
                _context.Statistics.Update(statistic);
            }

            user.ReportCount = user.ReportCount + request.TemplateData.Count;
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            //ignore
            //TODO: log this exception
        }

        return pdfResult;
    }

    public async Task<byte[]> GetAsync(GetReportRequest request)
    {
        var apiKey = _userAccessor.GetCurrentApiKey();
        var user = await _context.ApplicationUsers
            .FirstAsync(u => u.ApiKey == apiKey);

        if(user == null)
            throw new DomainErrorException("User not found.");

        if (user.ReportCount > MaxReportNumber)
            throw new DomainErrorException("You have reached the maximum number of reports allowed. Upgrade your subscription to proceed.");

        var key = $"{user.UserId}/{request.TemplateName}.cshtml";
        var htmlTemplate = await _storageService.GetContentAsync(key);

        var dataModel = JsonConvert.DeserializeObject<dynamic>(request.TemplateData.ToString() ?? "");
        
        var builtHtml = string.Empty;

        try
        {
            builtHtml = await _engine.CompileRenderStringAsync(request.TemplateName, htmlTemplate, dataModel);
        }
        catch (Exception ex)
        {
            throw new DomainErrorException("Template compiling error. " + ex.Message);
        }

        var pdfResult = Array.Empty<byte>();

        try
        {
            pdfResult = await _pdfConverter.ConvertAsync(builtHtml);
        }
        catch (Exception ex)
        {
            throw new DomainErrorException("PDF conversion error. " + ex.Message);
        }

        try
        {
            var period = DateTime.UtcNow.ToString("yyMM");

            var statistic = await _context.Statistics
            .Where(x => x.UserId == user.UserId && x.TemplateName == request.TemplateName && x.Period == period)
            .FirstOrDefaultAsync();

            if (statistic == null)
            {
                statistic = new Statistic
                {
                    UserId = user.UserId,
                    TemplateName = request.TemplateName,
                    Count = 1,
                    Period = period
                };

                await _context.Statistics.AddAsync(statistic);
            }
            else
            {
                statistic.Count = statistic.Count + 1;
                _context.Statistics.Update(statistic);
            }

            user.ReportCount = user.ReportCount + 1;
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            //ignore
            //TODO: log this exception
        }

        return pdfResult;
    }

    private string GetNewLine()
    {
        return "<style> .page-break { page-break-before: always; }</style> <div class=\"page-break\"></div>";
    }
}
