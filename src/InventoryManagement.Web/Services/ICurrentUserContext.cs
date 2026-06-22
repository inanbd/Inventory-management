using InventoryManagement.Web.Models.Entities;

namespace InventoryManagement.Web.Services;

/// <summary>
/// Resolves information about the currently authenticated user, scoped to the request.
/// </summary>
public interface ICurrentUserContext
{
    int? UserId { get; }

    Task<ApplicationUser?> GetUserAsync();

    /// <summary>The company the current user belongs to, or null if they have none yet.</summary>
    Task<int?> GetCompanyIdAsync();
}
