using InventoryManagement.Web.Data;
using InventoryManagement.Web.Models.Entities;
using InventoryManagement.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserContext _currentUser;

    public DashboardController(ApplicationDbContext db, ICurrentUserContext currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IActionResult> Index()
    {
        var companyId = await _currentUser.GetCompanyIdAsync();
        if (companyId is null)
            return RedirectToAction("Create", "Company");

        var company = await _db.Companies.FindAsync(companyId.Value);

        var vm = new DashboardViewModel
        {
            CompanyName = company?.Name ?? "Your company",
            EquipmentCount = await _db.Equipment.CountAsync(e => e.CompanyId == companyId),
            CustomerCount = await _db.Customers.CountAsync(c => c.CompanyId == companyId),
            InvoiceCount = await _db.Invoices.CountAsync(i => i.CompanyId == companyId),
            LowStockCount = await _db.Equipment.CountAsync(e => e.CompanyId == companyId && e.QuantityInStock <= 5),
            OutstandingTotal = await _db.Invoices
                .Where(i => i.CompanyId == companyId && i.Status == InvoiceStatus.Issued)
                .SumAsync(i => (decimal?)i.Total) ?? 0m,
            RecentInvoices = await _db.Invoices
                .Where(i => i.CompanyId == companyId)
                .Include(i => i.Customer)
                .OrderByDescending(i => i.Id)
                .Take(5)
                .ToListAsync()
        };

        return View(vm);
    }
}

public class DashboardViewModel
{
    public string CompanyName { get; set; } = string.Empty;
    public int EquipmentCount { get; set; }
    public int CustomerCount { get; set; }
    public int InvoiceCount { get; set; }
    public int LowStockCount { get; set; }
    public decimal OutstandingTotal { get; set; }
    public IReadOnlyList<Invoice> RecentInvoices { get; set; } = new List<Invoice>();
}
