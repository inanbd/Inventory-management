using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryManagement.Web.Models.Entities;

public enum InvoiceStatus
{
    Draft = 0,
    Issued = 1,
    Paid = 2,
    Cancelled = 3
}

public class Invoice
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    [Required, StringLength(50)]
    public string InvoiceNumber { get; set; } = string.Empty;

    public DateTime IssueDate { get; set; } = DateTime.UtcNow.Date;
    public DateTime? DueDate { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    [StringLength(1000)]
    public string? Notes { get; set; }

    /// <summary>Tax rate applied to the whole invoice, as a percentage (e.g. 15 = 15%).</summary>
    [Column(TypeName = "decimal(5,2)")]
    [Range(0, 100)]
    public decimal TaxRate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TaxAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedByUserId { get; set; }

    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();

    /// <summary>Recalculates subtotal, tax and total from the current lines.</summary>
    public void Recalculate()
    {
        Subtotal = Lines.Sum(l => l.LineTotal);
        TaxAmount = Math.Round(Subtotal * (TaxRate / 100m), 2);
        Total = Subtotal + TaxAmount;
    }
}
