using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.Web.Models.ViewModels;

public class CompanyFormViewModel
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
    [Display(Name = "Tax number")]
    public string? TaxNumber { get; set; }

    [Display(Name = "Current logo")]
    public string? LogoPath { get; set; }

    [Display(Name = "Logo")]
    public IFormFile? LogoFile { get; set; }
}
