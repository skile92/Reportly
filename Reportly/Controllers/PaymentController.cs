using Microsoft.AspNetCore.Mvc;
using Reportly.Models;
using Reportly.Services;

namespace Reportly.Controllers;

public class PaymentController : Controller
{
    private readonly IPaymentService _paymentService;

    public PaymentController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Success()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSubscription([FromBody] SubscriptionCommand command)
    {
        if (string.IsNullOrEmpty(command.SubscriptionId))
            return BadRequest();
        
        await _paymentService.SaveSubscriptionAsync(command.SubscriptionId);

        return Ok();
    }
}
