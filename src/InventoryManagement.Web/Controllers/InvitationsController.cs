using System.Security.Cryptography;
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

[Authorize(Roles = Roles.Owner)]
public class InvitationsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserContext _currentUser;
    private readonly UserManager<ApplicationUser> _userManager;

    public InvitationsController(
        ApplicationDbContext db,
        ICurrentUserContext currentUser,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _currentUser = currentUser;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var companyId = await _currentUser.GetCompanyIdAsync();
        if (companyId is null)
            return RedirectToAction("Create", "Company");

        ViewBag.Members = await _db.Users
            .Where(u => u.CompanyId == companyId.Value)
            .OrderBy(u => u.FullName)
            .ToListAsync();

        var invitations = await _db.CompanyInvitations
            .Where(i => i.CompanyId == companyId.Value)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        return View(invitations);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InviteViewModel model)
    {
        var companyId = await _currentUser.GetCompanyIdAsync();
        if (companyId is null)
            return RedirectToAction("Create", "Company");

        if (!Roles.All.Contains(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Invalid role.");

        if (await _userManager.FindByEmailAsync(model.Email) is not null)
            ModelState.AddModelError(nameof(model.Email), "A user with this email already exists.");

        var alreadyPending = await _db.CompanyInvitations.AnyAsync(i =>
            i.CompanyId == companyId.Value &&
            i.Email == model.Email &&
            i.Status == InvitationStatus.Pending);
        if (alreadyPending)
            ModelState.AddModelError(nameof(model.Email), "An invitation for this email is already pending.");

        if (!ModelState.IsValid)
        {
            TempData["Error"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Index));
        }

        var invitation = new CompanyInvitation
        {
            CompanyId = companyId.Value,
            Email = model.Email,
            Role = model.Role,
            Token = GenerateToken(),
            InvitedByUserId = _currentUser.UserId ?? 0
        };

        _db.CompanyInvitations.Add(invitation);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Invitation created. Share the invite link below with the new user.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(int id)
    {
        var companyId = await _currentUser.GetCompanyIdAsync();
        var invitation = await _db.CompanyInvitations.FirstOrDefaultAsync(i =>
            i.Id == id && i.CompanyId == companyId);

        if (invitation is not null && invitation.Status == InvitationStatus.Pending)
        {
            invitation.Status = InvitationStatus.Revoked;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Invitation revoked.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static string GenerateToken()
        => Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
}
