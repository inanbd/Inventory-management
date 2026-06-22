using Microsoft.AspNetCore.Identity;

namespace InventoryManagement.Web.Models.Entities;

/// <summary>
/// Application user. Each user belongs to (at most) a single company.
/// </summary>
public class ApplicationUser : IdentityUser<int>
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// The company this user belongs to. Null until the user creates or joins one.
    /// </summary>
    public int? CompanyId { get; set; }
    public Company? Company { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
