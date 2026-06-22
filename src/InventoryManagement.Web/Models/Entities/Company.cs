using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.Web.Models.Entities;

public class Company
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(50)]
    public string? Phone { get; set; }

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [StringLength(256)]
    public string? Website { get; set; }

    [StringLength(100)]
    public string? TaxNumber { get; set; }

    /// <summary>
    /// Relative path (under wwwroot) to the company logo, e.g. /uploads/logos/abc.png
    /// </summary>
    [StringLength(300)]
    public string? LogoPath { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
    public ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();
    public ICollection<Customer> Customers { get; set; } = new List<Customer>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public ICollection<CompanyInvitation> Invitations { get; set; } = new List<CompanyInvitation>();
}
