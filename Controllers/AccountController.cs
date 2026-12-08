using System.ComponentModel.DataAnnotations;
using CampusEvents.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class AccountController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, CampusDatabaseState database) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Register() => View("Credentials", new CredentialsInput());
    
    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Register(CredentialsInput input)
    {
        if (!database.Configured) return NotConfigured("Register", input);
        if (!ModelState.IsValid) return View("Credentials", input);
        var user = new ApplicationUser { UserName = input.Email.Trim(), Email = input.Email.Trim() };
        var result = await users.CreateAsync(user, input.Password);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Could not create an account with those details.");
            return View("Credentials", input);
        }
        var role = await users.AddToRoleAsync(user, "Participant");
        if (!role.Succeeded)
        {
            await users.DeleteAsync(user);
            return StatusCode(503);
        }
        await signIn.SignInAsync(user, false);
        return RedirectToAction("Index", "Events");
    }
    
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        View("Credentials", new CredentialsInput { ReturnUrl = returnUrl });
    
    [AllowAnonymous, HttpPost]
    public async Task<IActionResult> Login(CredentialsInput input)
    {
        if (!database.Configured) return NotConfigured("Login", input);
        if (!ModelState.IsValid) return View("Credentials", input);
        var result = await signIn.PasswordSignInAsync(input.Email.Trim(), input.Password, false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Sign-in unsuccessful. Check your details and try again later.");
            return View("Credentials", input);
        }
        return Url.IsLocalUrl(input.ReturnUrl) ? LocalRedirect(input.ReturnUrl!) : RedirectToAction("Index", "Events");
    }
    
    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Events");
    }

    [Authorize, HttpGet]
    public IActionResult Denied() => StatusCode(403);

    private IActionResult NotConfigured(string action, CredentialsInput input)
    {
        ViewData["Action"] = action;
        ModelState.AddModelError("", "Accounts are not available until the project database is configured.");
        return View("Credentials", input);
    }
}

public sealed class CredentialsInput
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = "";
    [Required, DataType(DataType.Password), StringLength(128)]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

