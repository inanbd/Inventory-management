using InventoryManagement.Web.Data;
using InventoryManagement.Web.Models.Entities;
using InventoryManagement.Web.Models.ViewModels;
using InventoryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Web.Controllers;

public class CustomersController : CompanyScopedController
{
    private readonly ApplicationDbContext _db;

    public CustomersController(ApplicationDbContext db, ICurrentUserContext currentUser)
        : base(currentUser)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customers = await _db.Customers
            .Where(c => c.CompanyId == CompanyId)
            .OrderBy(c => c.Name)
            .ToListAsync();
        return View(customers);
    }

    [HttpGet]
    public IActionResult Create() => View(new CustomerFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        _db.Customers.Add(new Customer
        {
            CompanyId = CompanyId,
            Name = model.Name,
            Email = model.Email,
            Phone = model.Phone,
            Address = model.Address,
            TaxNumber = model.TaxNumber
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Customer added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var customer = await GetOwnedAsync(id);
        if (customer is null)
            return NotFound();

        return View(new CustomerFormViewModel
        {
            Id = customer.Id,
            Name = customer.Name,
            Email = customer.Email,
            Phone = customer.Phone,
            Address = customer.Address,
            TaxNumber = customer.TaxNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CustomerFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var customer = await GetOwnedAsync(model.Id);
        if (customer is null)
            return NotFound();

        customer.Name = model.Name;
        customer.Email = model.Email;
        customer.Phone = model.Phone;
        customer.Address = model.Address;
        customer.TaxNumber = model.TaxNumber;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Customer updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await GetOwnedAsync(id);
        if (customer is null)
            return NotFound();

        var hasInvoices = await _db.Invoices.AnyAsync(i => i.CustomerId == id);
        if (hasInvoices)
        {
            TempData["Error"] = "Cannot delete a customer that has invoices.";
            return RedirectToAction(nameof(Index));
        }

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Customer deleted.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Quick-create endpoint used by the invoice screen; returns JSON.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickCreate(string name, string? email, string? phone)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { message = "Name is required." });

        var customer = new Customer
        {
            CompanyId = CompanyId,
            Name = name.Trim(),
            Email = email,
            Phone = phone
        };
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        return Json(new { id = customer.Id, name = customer.Name });
    }

    private async Task<Customer?> GetOwnedAsync(int id)
        => await _db.Customers.FirstOrDefaultAsync(c => c.Id == id && c.CompanyId == CompanyId);
}
