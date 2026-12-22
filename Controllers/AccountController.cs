using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UserManagement.Models;
using UserManagement.Services;
namespace UserManagement.Controllers;

[AllowAnonymous]
public class AccountController(AccountService accounts) : Controller
{
    [HttpGet] public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        var user = ModelState.IsValid ? await accounts.LoginAsync(model) : null;
        if (user is null) return Back("danger", "Invalid credentials or the account is blocked.");
        await SignInAsync(user);
        return RedirectToAction("Index", "Users");
    }

    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return Back("danger", string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
        return await accounts.RegisterAsync(model)
            ? Back("success", "You are registered. A confirmation email is on its way; you can sign in now.")
            : Back("danger", "An account with this email address already exists.");
    }

    [HttpGet]
    public async Task<IActionResult> Confirm(string token) =>
        !string.IsNullOrEmpty(token) && await accounts.ConfirmAsync(token)
            ? Back("success", "Email confirmed.")
            : Back("danger", "This confirmation link is invalid, expired or already used.");

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    public IActionResult Error() => Content("Something went wrong. Please try again later.");

    private IActionResult Back(string kind, string text)
    {
        TempData["Kind"] = kind;
        TempData["Message"] = text;
        return RedirectToAction(nameof(Login));
    }

    private Task SignInAsync(User user)
    {
        Claim[] claims = [new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.NormalizedEmail)];
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(new ClaimsPrincipal(identity));
    }
}
