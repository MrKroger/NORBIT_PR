namespace Norbit.DbCrud.Ef;

using Microsoft.EntityFrameworkCore;
using Norbit.DbCrud.Models;

/// <summary>
/// Контекст Entity Framework Core для базы данных ShopAnalytics.
/// </summary>
public sealed class ShopDbContext : DbContext
{
    /// <summary>
    /// Инициализирует новый экземпляр контекста.
    /// </summary>
    /// <param name="options">Настройки контекста.</param>
    public ShopDbContext(DbContextOptions<ShopDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Получает набор товаров.
    /// </summary>
    public DbSet<Product> Products => Set<Product>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");

            entity.HasKey(product => product.Id);

            entity.Property(product => product.Id)
                .HasColumnName("Id")
                .ValueGeneratedOnAdd();

            entity.Property(product => product.Sku)
                .HasColumnName("Sku")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(product => product.Name)
                .HasColumnName("Name")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(product => product.CategoryId)
                .HasColumnName("CategoryId");

            entity.Property(product => product.SupplierId)
                .HasColumnName("SupplierId");

            entity.Property(product => product.Price)
                .HasColumnName("Price")
                .HasColumnType("decimal(18,2)");

            entity.Property(product => product.StockQuantity)
                .HasColumnName("StockQuantity");

            entity.Property(product => product.IsActive)
                .HasColumnName("IsActive");

            entity.Property(product => product.CreatedAt)
                .HasColumnName("CreatedAt")
                .HasColumnType("datetime2(0)");

            entity.Property(product => product.UpdatedAt)
                .HasColumnName("UpdatedAt")
                .HasColumnType("datetime2(0)");

            entity.HasIndex(product => product.Sku)
                .IsUnique();
        });
    }
}
