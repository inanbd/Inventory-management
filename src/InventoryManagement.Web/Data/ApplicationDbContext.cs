using InventoryManagement.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Web.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyInvitation> CompanyInvitations => Set<CompanyInvitation>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(b =>
        {
            b.HasOne(u => u.Company)
                .WithMany(c => c.Users)
                .HasForeignKey(u => u.CompanyId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CompanyInvitation>(b =>
        {
            b.HasIndex(i => i.Token).IsUnique();
            b.HasOne(i => i.Company)
                .WithMany(c => c.Invitations)
                .HasForeignKey(i => i.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Equipment>(b =>
        {
            b.HasOne(e => e.Company)
                .WithMany(c => c.Equipment)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(e => new { e.CompanyId, e.Sku });
        });

        builder.Entity<StockMovement>(b =>
        {
            b.HasOne(s => s.Equipment)
                .WithMany(e => e.StockMovements)
                .HasForeignKey(s => s.EquipmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Customer>(b =>
        {
            b.HasOne(c => c.Company)
                .WithMany(c => c.Customers)
                .HasForeignKey(c => c.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Invoice>(b =>
        {
            b.HasIndex(i => new { i.CompanyId, i.InvoiceNumber }).IsUnique();
            b.HasOne(i => i.Company)
                .WithMany(c => c.Invoices)
                .HasForeignKey(i => i.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(i => i.Customer)
                .WithMany(c => c.Invoices)
                .HasForeignKey(i => i.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InvoiceLine>(b =>
        {
            b.HasOne(l => l.Invoice)
                .WithMany(i => i.Lines)
                .HasForeignKey(l => l.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(l => l.Equipment)
                .WithMany()
                .HasForeignKey(l => l.EquipmentId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
