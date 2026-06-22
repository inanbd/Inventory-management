using InventoryManagement.Web.Data;
using InventoryManagement.Web.Models.Entities;
using InventoryManagement.Web.Models.ViewModels;
using InventoryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Web.Controllers;

public class InventoryController : CompanyScopedController
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserContext _currentUser;

    public InventoryController(ApplicationDbContext db, ICurrentUserContext currentUser)
        : base(currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var items = await _db.Equipment
            .Where(e => e.CompanyId == CompanyId)
            .OrderBy(e => e.Name)
            .ToListAsync();
        return View(items);
    }

    [HttpGet]
    public IActionResult Create() => View(new EquipmentFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EquipmentFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var equipment = new Equipment
        {
            CompanyId = CompanyId,
            Name = model.Name,
            Sku = model.Sku,
            Description = model.Description,
            Unit = model.Unit,
            UnitPrice = model.UnitPrice,
            QuantityInStock = model.QuantityInStock
        };
        _db.Equipment.Add(equipment);

        if (model.QuantityInStock > 0)
        {
            _db.StockMovements.Add(new StockMovement
            {
                Equipment = equipment,
                Type = StockMovementType.In,
                Quantity = model.QuantityInStock,
                ResultingQuantity = model.QuantityInStock,
                Note = "Opening stock",
                CreatedByUserId = _currentUser.UserId ?? 0
            });
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Equipment added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var equipment = await GetOwnedAsync(id);
        if (equipment is null)
            return NotFound();

        return View(new EquipmentFormViewModel
        {
            Id = equipment.Id,
            Name = equipment.Name,
            Sku = equipment.Sku,
            Description = equipment.Description,
            Unit = equipment.Unit,
            UnitPrice = equipment.UnitPrice,
            QuantityInStock = equipment.QuantityInStock
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EquipmentFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var equipment = await GetOwnedAsync(model.Id);
        if (equipment is null)
            return NotFound();

        equipment.Name = model.Name;
        equipment.Sku = model.Sku;
        equipment.Description = model.Description;
        equipment.Unit = model.Unit;
        equipment.UnitPrice = model.UnitPrice;
        equipment.UpdatedAt = DateTime.UtcNow;
        // Stock level is changed only through AdjustStock, not here.

        await _db.SaveChangesAsync();
        TempData["Success"] = "Equipment updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AdjustStock(int id)
    {
        var equipment = await GetOwnedAsync(id);
        if (equipment is null)
            return NotFound();

        return View(new StockAdjustViewModel
        {
            EquipmentId = equipment.Id,
            EquipmentName = equipment.Name,
            CurrentQuantity = equipment.QuantityInStock
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustStock(StockAdjustViewModel model)
    {
        var equipment = await GetOwnedAsync(model.EquipmentId);
        if (equipment is null)
            return NotFound();

        model.EquipmentName = equipment.Name;
        model.CurrentQuantity = equipment.QuantityInStock;

        if (model.Type == StockMovementType.Out && model.Quantity > equipment.QuantityInStock)
            ModelState.AddModelError(nameof(model.Quantity),
                $"Cannot remove {model.Quantity}; only {equipment.QuantityInStock} in stock.");

        if (!ModelState.IsValid)
            return View(model);

        equipment.QuantityInStock += model.Type == StockMovementType.In
            ? model.Quantity
            : -model.Quantity;
        equipment.UpdatedAt = DateTime.UtcNow;

        _db.StockMovements.Add(new StockMovement
        {
            EquipmentId = equipment.Id,
            Type = model.Type,
            Quantity = model.Quantity,
            ResultingQuantity = equipment.QuantityInStock,
            Note = model.Note,
            CreatedByUserId = _currentUser.UserId ?? 0
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Stock updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var equipment = await GetOwnedAsync(id);
        if (equipment is null)
            return NotFound();

        _db.Equipment.Remove(equipment);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Equipment deleted.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Quick-create endpoint used by the invoice screen; returns JSON.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickCreate(string name, decimal unitPrice, int quantityInStock)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { message = "Name is required." });

        var equipment = new Equipment
        {
            CompanyId = CompanyId,
            Name = name.Trim(),
            UnitPrice = unitPrice < 0 ? 0 : unitPrice,
            QuantityInStock = quantityInStock < 0 ? 0 : quantityInStock
        };
        _db.Equipment.Add(equipment);
        await _db.SaveChangesAsync();

        return Json(new
        {
            id = equipment.Id,
            name = equipment.Name,
            unitPrice = equipment.UnitPrice,
            quantityInStock = equipment.QuantityInStock
        });
    }

    private async Task<Equipment?> GetOwnedAsync(int id)
        => await _db.Equipment.FirstOrDefaultAsync(e => e.Id == id && e.CompanyId == CompanyId);
}
