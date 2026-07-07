using InventoryManagement.Web.Data;
using InventoryManagement.Web.Models.Entities;
using InventoryManagement.Web.Models.ViewModels;
using InventoryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Web.Controllers;

public class InvoicesController : CompanyScopedController
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserContext _currentUser;

    public InvoicesController(ApplicationDbContext db, ICurrentUserContext currentUser)
        : base(currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var invoices = await _db.Invoices
            .Where(i => i.CompanyId == CompanyId)
            .Include(i => i.Customer)
            .OrderByDescending(i => i.IssueDate)
            .ThenByDescending(i => i.Id)
            .ToListAsync();
        return View(invoices);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var invoice = await _db.Invoices
            .Where(i => i.Id == id && i.CompanyId == CompanyId)
            .Include(i => i.Customer)
            .Include(i => i.Lines)
            .FirstOrDefaultAsync();

        if (invoice is null)
            return NotFound();

        return View(invoice);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new InvoiceFormViewModel
        {
            InvoiceNumber = await GenerateInvoiceNumberAsync(),
            Lines = new List<InvoiceLineInput> { new() }
        };
        await PopulateLookupsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(InvoiceFormViewModel model)
    {
        // Drop blank line rows submitted by the dynamic form. Model binding has
        // already validated every submitted index, so clear the line-item state
        // and re-validate only the rows we're keeping (indices may have shifted).
        model.Lines = model.Lines
            .Where(l => l.EquipmentId is not null || !string.IsNullOrWhiteSpace(l.Description))
            .ToList();

        foreach (var key in ModelState.Keys.Where(k => k.StartsWith("Lines")).ToList())
            ModelState.Remove(key);

        for (var i = 0; i < model.Lines.Count; i++)
            TryValidateModel(model.Lines[i], $"Lines[{i}]");

        if (model.Lines.Count == 0)
            ModelState.AddModelError(string.Empty, "Add at least one line item.");

        var customerOwned = await _db.Customers
            .AnyAsync(c => c.Id == model.CustomerId && c.CompanyId == CompanyId);
        if (!customerOwned)
            ModelState.AddModelError(nameof(model.CustomerId), "Please select a valid customer.");

        if (await _db.Invoices.AnyAsync(i => i.CompanyId == CompanyId && i.InvoiceNumber == model.InvoiceNumber))
            ModelState.AddModelError(nameof(model.InvoiceNumber), "This invoice number is already in use.");

        // Load equipment referenced by the lines (company-scoped).
        var equipmentIds = model.Lines.Where(l => l.EquipmentId is not null)
            .Select(l => l.EquipmentId!.Value).Distinct().ToList();
        var equipmentById = await _db.Equipment
            .Where(e => e.CompanyId == CompanyId && equipmentIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id);

        foreach (var line in model.Lines)
        {
            if (line.EquipmentId is { } eqId && !equipmentById.ContainsKey(eqId))
                ModelState.AddModelError(string.Empty, "An invoice line references an unknown item.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model);
            return View(model);
        }

        var invoice = new Invoice
        {
            CompanyId = CompanyId,
            CustomerId = model.CustomerId,
            InvoiceNumber = model.InvoiceNumber,
            IssueDate = model.IssueDate,
            DueDate = model.DueDate,
            Status = model.Status,
            TaxRate = model.TaxRate,
            Notes = model.Notes,
            CreatedByUserId = _currentUser.UserId ?? 0
        };

        foreach (var line in model.Lines)
        {
            invoice.Lines.Add(new InvoiceLine
            {
                EquipmentId = line.EquipmentId,
                Description = line.Description,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice
            });

            // Reduce stock for tracked items and record the movement.
            if (line.EquipmentId is { } eqId && equipmentById.TryGetValue(eqId, out var equipment))
            {
                equipment.QuantityInStock = Math.Max(0, equipment.QuantityInStock - line.Quantity);
                equipment.UpdatedAt = DateTime.UtcNow;
                _db.StockMovements.Add(new StockMovement
                {
                    EquipmentId = equipment.Id,
                    Type = StockMovementType.Out,
                    Quantity = line.Quantity,
                    ResultingQuantity = equipment.QuantityInStock,
                    Note = $"Invoice {invoice.InvoiceNumber}",
                    CreatedByUserId = _currentUser.UserId ?? 0
                });
            }
        }

        invoice.Recalculate();
        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Invoice created.";
        return RedirectToAction(nameof(Details), new { id = invoice.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(int id, InvoiceStatus status)
    {
        var invoice = await _db.Invoices
            .FirstOrDefaultAsync(i => i.Id == id && i.CompanyId == CompanyId);
        if (invoice is null)
            return NotFound();

        invoice.Status = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Invoice marked as {status}.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateLookupsAsync(InvoiceFormViewModel model)
    {
        model.AvailableCustomers = await _db.Customers
            .Where(c => c.CompanyId == CompanyId)
            .OrderBy(c => c.Name)
            .ToListAsync();

        model.AvailableEquipment = await _db.Equipment
            .Where(e => e.CompanyId == CompanyId)
            .OrderBy(e => e.Name)
            .ToListAsync();
    }

    private async Task<string> GenerateInvoiceNumberAsync()
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"INV-{year}-";
        var count = await _db.Invoices
            .CountAsync(i => i.CompanyId == CompanyId && i.InvoiceNumber.StartsWith(prefix));
        return $"{prefix}{(count + 1):D4}";
    }
}
