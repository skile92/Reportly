using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reportly.Infrastructure;
using Reportly.Models;
using Reportly.Services;

namespace Reportly.Controllers;

public class DashboardController : Controller
{
    private readonly IAdministrationService _administrationService;

    public DashboardController(IAdministrationService administrationService)
    {
        _administrationService = administrationService;
    }

    [HttpGet]
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    public async Task<IActionResult> Index()
    {
        var basicInfo = await _administrationService.GetBasicInfoAsync();
        var templates = await _administrationService.GetTemplatesAsync();

        var model = new DashboardModel
        {
            BasicInfo = basicInfo,
            Templates = templates
        };
            
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    public async Task<IActionResult> UploadTemplate(IFormFile TemplateFile, string TemplateName)
    {
        var templateFile = TemplateFile;
        var name = TemplateName;

        if (templateFile == null || templateFile.Length == 0)
        {
            ModelState.AddModelError("", "Please select a file to upload.");
            return RedirectToAction("Index");
        }

        // Optional: validate file extension
        var allowedExtensions = new[] { ".html", ".cshtml" };
        var extension = Path.GetExtension(templateFile.FileName).ToLower();
        if (!Array.Exists(allowedExtensions, e => e == extension))
        {
            ModelState.AddModelError("", "Invalid file type. Only .html and .cshtml are allowed.");
            return RedirectToAction("Index");
        }
        using (var stream = templateFile.OpenReadStream())
        {
            await _administrationService.UploadTemplateAsync(stream, name);
        }
        
        ViewBag.Message = "File uploaded successfully!";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> DownloadTemplate(int id)
    {
        var data = await _administrationService.DownloadTemplateAsync(id);

        return File(data, "text/html", "template.html");
    }

    [HttpPost]
    [Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
    public async Task<IActionResult> DeleteTemplate(int id)
    {
        await _administrationService.DeleteTemplateAsync(id);
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> GenerateApiKey()
    {
        await _administrationService.GenerateApiKeyAsync();
        return RedirectToAction("Index");
    }
}
