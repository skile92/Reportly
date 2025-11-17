using Amazon.CognitoIdentityProvider.Model;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Reportly.Infrastructure;
using Reportly.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Reportly.Controllers;

public class AccountController : Controller
{
    private readonly IAccountService _accountService;

    public AccountController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet]
    public IActionResult Signup()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Signup(string email, string password)
    {
        try
        {
            var response = await _accountService.RegisterUserAsync(email, password);

            if (response.UserConfirmed == null || response.UserConfirmed.Value)
                return RedirectToAction("Login");

            return RedirectToAction("ConfirmEmail", new { email });
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View();
        }
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        try
        {
            var authResponse = await _accountService.LoginAsync(email, password);

            var idToken = authResponse.AuthenticationResult.IdToken;
            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(idToken);
            var cognitoUserId = jwtToken.Claims.FirstOrDefault(c => c.Type == "sub")?.Value;

            if (string.IsNullOrEmpty(cognitoUserId))
                throw new DomainErrorException("Error happened. Please contact support.");

            await _accountService.SaveUserIfNotExistsAsync(cognitoUserId, email);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, cognitoUserId),
                new Claim(ClaimTypes.Name, email)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return RedirectToAction("", "Dashboard");
        }
        catch(UserNotConfirmedException)
        {
            return RedirectToAction("ConfirmEmail", new { email });
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View();
        }
    }

    [HttpGet]
    public IActionResult ConfirmEmail()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> ConfirmEmail(string email, string code)
    {
        try
        {
            await _accountService.ConfirmUserAsync(email, code);
            TempData["Message"] = "Your email has been verified successfully. Please log in.";
            return RedirectToAction("Login");
        }
        catch (Exception ex)
        {
            ViewBag.Error = ex.Message;
            return View();
        }
    }

    [HttpGet]
    public async Task<IActionResult> ResendCode(string email)
    {
        if (string.IsNullOrEmpty(email))
        {
            ViewBag.Error = "Email is not provided.";
            return View("ConfirmEmail", ViewBag);
        }

        await _accountService.ResendConfirmationCodeAsync(email);

        ViewBag.Message = "Verification code has been resent to your email.";

        return View("ConfirmEmail", ViewBag);
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Account");
    }
}
