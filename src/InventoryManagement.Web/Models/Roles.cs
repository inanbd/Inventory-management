namespace InventoryManagement.Web.Models;

/// <summary>
/// Application role names. Owner has full control of the company; Member has
/// access to the operational modules (inventory, customers, invoices).
/// </summary>
public static class Roles
{
    public const string Owner = "Owner";
    public const string Member = "Member";

    public static readonly string[] All = { Owner, Member };
}
