using InventoryManagement.Web.Data;
using InventoryManagement.Web.Models;
using InventoryManagement.Web.Models.Entities;
using InventoryManagement.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Web.Controllers;

[Authorize]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Register(string? token)
    {
        var model = new RegisterViewModel { InvitationToken = token };
        if (!string.IsNullOrEmpty(token))
        {
            var invitation = await _db.CompanyInvitations
                .Include(i => i.Company)
                .FirstOrDefaultAsync(i => i.Token == token);

            if (invitation is { } inv && inv.IsValid)
            {
                model.Email = inv.Email;
                ViewBag.InvitedCompany = inv.Company.Name;
            }
            else
            {
                ViewBag.InvalidInvitation = true;
            }
        }
        return View(model);
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        CompanyInvitation? invitation = null;
        if (!string.IsNullOrEmpty(model.InvitationToken))
        {
            invitation = await _db.CompanyInvitations
                .FirstOrDefaultAsync(i => i.Token == model.InvitationToken);

            if (invitation is null || !invitation.IsValid)
            {
                ModelState.AddModelError(string.Empty, "This invitation is invalid or has expired.");
                return View(model);
            }

            // The invitation is bound to a specific email address; don't let the
            // link be used to register a different (arbitrary) account.
            if (!string.Equals(model.Email, invitation.Email, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(model.Email),
                    "This invitation was sent to a different email address.");
                return View(model);
            }
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            CompanyId = invitation?.CompanyId
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        if (invitation is not null)
        {
            await _userManager.AddToRoleAsync(user, invitation.Role);
            invitation.Status = InvitationStatus.Accepted;
            invitation.AcceptedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        await _signInManager.SignInAsync(user, isPersistent: false);

        return user.CompanyId is null
            ? RedirectToAction("Create", "Company")
            : RedirectToAction("Index", "Dashboard");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
        => View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Login");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
