using Microsoft.EntityFrameworkCore;
using Reportly.Entities;
using Reportly.Infrastructure;
using Reportly.Models;
using Reportly.Persistance;

namespace Reportly.Services;

public class AdministrationService : IAdministrationService
{
    private int MaxTemplateNumber = 20; //TODO: move this to settings
    private int MaxReportNumber = 1000; //TODO: move this to settings
    private decimal SubscriptionPriceUsd = 9.99m; //TODO: move this to settings

    private readonly IStorageService _storageService;
    private readonly IPaymentService _paymentService;
    private readonly ReportlyDbContext _context;
    private readonly IUserAccessor _userAccessor;

    public AdministrationService(IStorageService storageService, IPaymentService paymentService, ReportlyDbContext context, IUserAccessor userAccessor)
    {
        _storageService = storageService;
        _context = context;
        _userAccessor = userAccessor;
        _paymentService = paymentService;
    }

    public async Task<BasicInfoResponse> GetBasicInfoAsync()
    {
        var userId = _userAccessor.GetCurrentUserId();

        var user = await _context.ApplicationUsers.FirstAsync(x => x.UserId == userId);

        var templates = await _context.Templates.Where(x => x.UserId == userId).ToListAsync();

        return new BasicInfoResponse
        {
            TemplatesCount = templates.Count,
            MaxTemplates = MaxTemplateNumber,
            ReportsCount = user.ReportCount,
            MaxReports = MaxReportNumber,
            SubscriptionEnds = user.ValidUntil,
            ApiKey = user.ApiKey,
            IsTrial = user.IsTrial,
            PaymentsOk = !user.PaymentFailed
        };
    }

    public async Task<List<TemplateResponse>> GetTemplatesAsync()
    {
        var userId = _userAccessor.GetCurrentUserId();
        var templates = await _context.Templates.Where(x => x.UserId == userId).ToListAsync();

        var templatesResponse = templates
            .Select(x => new TemplateResponse
            {
                Id = x.Id,
                Name = x.Name
            }).ToList();

        return templatesResponse;
    }

    public async Task AddTemplateAsync(CreateTemplateCommand command)
    {
        command.TemplateName = command.TemplateName + ".liquid";

        var userId = _userAccessor.GetCurrentUserId();
        var templateCount = await _context.Templates.CountAsync(x => x.UserId == userId);

        if (templateCount >= MaxTemplateNumber)
            throw new DomainErrorException("Maximum number of templates reached. Upgrade your subscription to proceed.");

        var templateLocation = userId + "/" + command.TemplateName;

        var templateExists = await _context.Templates.AnyAsync(x => x.Location == templateLocation);
        if (templateExists)
            throw new DomainErrorException("Template with this name already exists. Please choose a different name."); 

        var newTemplate = new Template
        {
            UserId = userId,
            Name = command.TemplateName,
            Location = templateLocation
        };

        await _context.Templates.AddAsync(newTemplate);

        await _context.SaveChangesAsync();
    }

    public async Task UploadTemplateAsync(Stream stream, string name)
    {
        var userId = _userAccessor.GetCurrentUserId();
        var key = userId + "/" + name + ".liquid";

        var exists = await _context.Templates.AnyAsync(t => t.UserId == userId && t.Name == name);
        if (exists)
            throw new DomainErrorException("A template with the same name already exists. Please choose a different name.");

        var template = new Template
        {
            Name = name,
            UserId = userId,
            Location = key
        };

        await _storageService.AddContentAsync(key, stream);

        await _context.Templates.AddAsync(template);

        await _context.SaveChangesAsync();
    }

    public async Task<byte[]> DownloadTemplateAsync(int id)
    {
        var userId = _userAccessor.GetCurrentUserId();

        var template = await _context.Templates.FirstAsync(t => t.Id == id && t.UserId == userId);

        var content = await _storageService.GetAsync(template.Location);

        return content;
    }

    public async Task DeleteTemplateAsync(int id)
    {
        var userId = _userAccessor.GetCurrentUserId();
        var template = await _context.Templates.FirstAsync(t => t.Id == id && t.UserId == userId);

        _context.Templates.Remove(template);

        await _context.SaveChangesAsync();

        try
        {
            await _storageService.DeleteAsync(template.Location);
        }
        catch
        {
            // ignored
        }
    }

    public async Task GenerateApiKeyAsync()
    {
        var userId = _userAccessor.GetCurrentUserId();

        var appUser = await _context.ApplicationUsers.Where(x => x.UserId == userId).FirstAsync();

        appUser.ApiKey = Guid.NewGuid().ToString();

        await _context.SaveChangesAsync();
    }
}
