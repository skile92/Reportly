using Microsoft.AspNetCore.Mvc;

namespace Reportly.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Documentation()
    {
        return View();
    }

    public IActionResult Error(string? message)
    {
        ViewBag.ErrorMessage = message ?? "Oops! Something went wrong.";
        return View();
    }
}