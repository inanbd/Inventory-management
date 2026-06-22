using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.Web.Models.Entities;

public enum StockMovementType
{
    /// <summary>Stock added (purchase, restock, correction up).</summary>
    In = 0,
    /// <summary>Stock removed (sale, damage, correction down).</summary>
    Out = 1
}

/// <summary>
/// An audit record of a single change to an equipment item's stock level.
/// </summary>
public class StockMovement
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;

    public StockMovementType Type { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; }

    /// <summary>Stock level after this movement was applied.</summary>
    public int ResultingQuantity { get; set; }

    [StringLength(300)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedByUserId { get; set; }
}
