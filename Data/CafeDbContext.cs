using Microsoft.EntityFrameworkCore;
using RiwaqCafe.Models;

namespace RiwaqCafe.Data;

/// <summary>
/// Entity Framework Core (Code First) context. The SQL Server tables are generated
/// from these model classes with:  Add-Migration InitialCreate  →  Update-Database
/// </summary>
public class CafeDbContext : DbContext
{
    public CafeDbContext(DbContextOptions<CafeDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductAddon> ProductAddons => Set<ProductAddon>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
    public DbSet<OrderDetailAddon> OrderDetailAddons => Set<OrderDetailAddon>();
    public DbSet<Employee> Employees => Set<Employee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Categories 1 ── * Products  (a category with products cannot be deleted)
        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Products 1 ── * ProductAddons  (deleting a product removes its add-ons)
        modelBuilder.Entity<ProductAddon>()
            .HasOne(a => a.Product)
            .WithMany(p => p.Addons)
            .HasForeignKey(a => a.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // Orders 1 ── * OrderDetails
        modelBuilder.Entity<OrderDetail>()
            .HasOne(d => d.Order)
            .WithMany(o => o.OrderDetails)
            .HasForeignKey(d => d.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Products 1 ── * OrderDetails  (products used in orders are protected)
        modelBuilder.Entity<OrderDetail>()
            .HasOne(d => d.Product)
            .WithMany(p => p.OrderDetails)
            .HasForeignKey(d => d.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // OrderDetails 1 ── * OrderDetailAddons
        modelBuilder.Entity<OrderDetailAddon>()
            .HasOne(x => x.OrderDetail)
            .WithMany(d => d.OrderDetailAddons)
            .HasForeignKey(x => x.OrderDetailId)
            .OnDelete(DeleteBehavior.Cascade);

        // ProductAddons 1 ── * OrderDetailAddons  (add-ons used in orders are protected)
        modelBuilder.Entity<OrderDetailAddon>()
            .HasOne(x => x.Addon)
            .WithMany(a => a.OrderDetailAddons)
            .HasForeignKey(x => x.AddonId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Order>()
            .HasIndex(o => o.OrderNumber)
            .IsUnique();

        modelBuilder.Entity<Order>()
            .HasIndex(o => o.OrderStatus);

        modelBuilder.Entity<Order>()
            .Property(o => o.OrderStatus)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<Employee>()
            .HasIndex(e => e.UserName)
            .IsUnique();
    }
}
