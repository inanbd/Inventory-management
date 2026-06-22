using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.Web.Models.ViewModels;

public class EquipmentFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Sku { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(50)]
    public string? Unit { get; set; }

    [Display(Name = "Unit price")]
    [Range(0, double.MaxValue)]
    public decimal UnitPrice { get; set; }

    /// <summary>Only used when creating; afterwards stock is changed via adjustments.</summary>
    [Display(Name = "Opening stock")]
    [Range(0, int.MaxValue)]
    public int QuantityInStock { get; set; }
}

public class StockAdjustViewModel
{
    public int EquipmentId { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public int CurrentQuantity { get; set; }

    [Required]
    [Display(Name = "Movement type")]
    public Entities.StockMovementType Type { get; set; } = Entities.StockMovementType.In;

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [StringLength(300)]
    public string? Note { get; set; }
}
