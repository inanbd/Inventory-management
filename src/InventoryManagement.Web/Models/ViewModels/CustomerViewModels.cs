using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.Web.Models.ViewModels;

public class CustomerFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [StringLength(50)]
    public string? Phone { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(100)]
    [Display(Name = "Tax number")]
    public string? TaxNumber { get; set; }
}
