using System.ComponentModel.DataAnnotations;
using InventoryManagement.Web.Models.Entities;

namespace InventoryManagement.Web.Models.ViewModels;

public class InvoiceLineInput
{
    public int? EquipmentId { get; set; }

    [Required, StringLength(300)]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [Range(0, double.MaxValue)]
    public decimal UnitPrice { get; set; }
}

public class InvoiceFormViewModel
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Invoice number")]
    public string InvoiceNumber { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Issue date")]
    public DateTime IssueDate { get; set; } = DateTime.UtcNow.Date;

    [DataType(DataType.Date)]
    [Display(Name = "Due date")]
    public DateTime? DueDate { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    [Display(Name = "Tax rate (%)")]
    [Range(0, 100)]
    public decimal TaxRate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public List<InvoiceLineInput> Lines { get; set; } = new();

    // Populated by the controller for rendering the form (not bound on post).
    public IReadOnlyList<Customer> AvailableCustomers { get; set; } = new List<Customer>();
    public IReadOnlyList<Equipment> AvailableEquipment { get; set; } = new List<Equipment>();
}
