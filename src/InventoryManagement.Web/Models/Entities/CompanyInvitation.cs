using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.Web.Models.Entities;

public enum InvitationStatus
{
    Pending = 0,
    Accepted = 1,
    Revoked = 2
}

public class CompanyInvitation
{
    public int Id { get; set; }

    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Opaque token used to build the accept link.
    /// </summary>
    [Required, StringLength(100)]
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Role the invited user will be granted (e.g. "Member" or "Owner").
    /// </summary>
    [Required, StringLength(50)]
    public string Role { get; set; } = Roles.Member;

    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; } = DateTime.UtcNow.AddDays(7);
    public DateTime? AcceptedAt { get; set; }

    public int InvitedByUserId { get; set; }

    public bool IsValid => Status == InvitationStatus.Pending && ExpiresAt > DateTime.UtcNow;
}
