using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.Web.Models.ViewModels;

public class InviteViewModel
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = Roles.Member;
}
