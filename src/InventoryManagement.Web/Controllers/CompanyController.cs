using InventoryManagement.Web.Data;
using InventoryManagement.Web.Models;
using InventoryManagement.Web.Models.Entities;
using InventoryManagement.Web.Models.ViewModels;
using InventoryManagement.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Web.Controllers;

[Authorize]
public class CompanyController : Controller
{
    private static readonly string[] AllowedLogoExtensions = { ".png", ".jpg", ".jpeg", ".gif", ".webp" };
    private const long MaxLogoBytes = 2 * 1024 * 1024; // 2 MB

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ICurrentUserContext _currentUser;
    private readonly IWebHostEnvironment _environment;

    public CompanyController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ICurrentUserContext currentUser,
        IWebHostEnvironment environment)
    {
        _db = db;
        _userManager = userManager;
        _signInManager = signInManager;
        _currentUser = currentUser;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (await _currentUser.GetCompanyIdAsync() is not null)
            return RedirectToAction(nameof(Details));

        return View(new CompanyFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompanyFormViewModel model)
    {
        var user = await _currentUser.GetUserAsync();
        if (user is null)
            return Challenge();

        if (user.CompanyId is not null)
            return RedirectToAction(nameof(Details));

        await ValidateLogoAsync(model.LogoFile);
        if (!ModelState.IsValid)
            return View(model);

        var company = new Company
        {
            Name = model.Name,
            Address = model.Address,
            Phone = model.Phone,
            Email = model.Email,
            Website = model.Website,
            TaxNumber = model.TaxNumber
        };

        if (model.LogoFile is not null)
            company.LogoPath = await SaveLogoAsync(model.LogoFile);

        _db.Companies.Add(company);
        await _db.SaveChangesAsync();

        user.CompanyId = company.Id;
        await _userManager.UpdateAsync(user);
        await _userManager.AddToRoleAsync(user, Roles.Owner);

        // Refresh the auth cookie so the newly granted Owner role takes effect
        // immediately (otherwise it wouldn't appear until the next sign-in).
        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Company created successfully.";
        return RedirectToAction(nameof(Details));
    }

    [HttpGet]
    public async Task<IActionResult> Details()
    {
        var companyId = await _currentUser.GetCompanyIdAsync();
        if (companyId is null)
            return RedirectToAction(nameof(Create));

        var company = await _db.Companies.FindAsync(companyId.Value);
        if (company is null)
            return RedirectToAction(nameof(Create));

        return View(company);
    }

    [HttpGet]
    [Authorize(Roles = Roles.Owner)]
    public async Task<IActionResult> Edit()
    {
        var companyId = await _currentUser.GetCompanyIdAsync();
        if (companyId is null)
            return RedirectToAction(nameof(Create));

        var company = await _db.Companies.FindAsync(companyId.Value);
        if (company is null)
            return RedirectToAction(nameof(Create));

        return View(new CompanyFormViewModel
        {
            Id = company.Id,
            Name = company.Name,
            Address = company.Address,
            Phone = company.Phone,
            Email = company.Email,
            Website = company.Website,
            TaxNumber = company.TaxNumber,
            LogoPath = company.LogoPath
        });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Owner)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CompanyFormViewModel model)
    {
        var companyId = await _currentUser.GetCompanyIdAsync();
        if (companyId is null || companyId.Value != model.Id)
            return Forbid();

        var company = await _db.Companies.FindAsync(companyId.Value);
        if (company is null)
            return RedirectToAction(nameof(Create));

        await ValidateLogoAsync(model.LogoFile);
        if (!ModelState.IsValid)
        {
            model.LogoPath = company.LogoPath;
            return View(model);
        }

        company.Name = model.Name;
        company.Address = model.Address;
        company.Phone = model.Phone;
        company.Email = model.Email;
        company.Website = model.Website;
        company.TaxNumber = model.TaxNumber;

        if (model.LogoFile is not null)
        {
            DeleteLogo(company.LogoPath);
            company.LogoPath = await SaveLogoAsync(model.LogoFile);
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Company details updated.";
        return RedirectToAction(nameof(Details));
    }

    private Task ValidateLogoAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            return Task.CompletedTask;

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedLogoExtensions.Contains(ext))
            ModelState.AddModelError(nameof(CompanyFormViewModel.LogoFile),
                "Logo must be a PNG, JPG, GIF or WEBP image.");

        if (file.Length > MaxLogoBytes)
            ModelState.AddModelError(nameof(CompanyFormViewModel.LogoFile),
                "Logo must be 2 MB or smaller.");

        return Task.CompletedTask;
    }

    private async Task<string> SaveLogoAsync(IFormFile file)
    {
        var uploadsRoot = Path.Combine(_environment.WebRootPath, "uploads", "logos");
        Directory.CreateDirectory(uploadsRoot);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadsRoot, fileName);

        await using (var stream = System.IO.File.Create(fullPath))
            await file.CopyToAsync(stream);

        return $"/uploads/logos/{fileName}";
    }

    private void DeleteLogo(string? logoPath)
    {
        if (string.IsNullOrEmpty(logoPath))
            return;

        var fullPath = Path.Combine(_environment.WebRootPath, logoPath.TrimStart('/'));
        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }
}
