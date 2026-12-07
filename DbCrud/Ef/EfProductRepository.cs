namespace Norbit.DbCrud.Ef;

using Microsoft.EntityFrameworkCore;
using Norbit.DbCrud.Abstractions;
using Norbit.DbCrud.Models;

/// <summary>
/// Репозиторий товаров на основе Entity Framework Core.
/// </summary>
public sealed class EfProductRepository : IProductRepository
{
    private readonly ShopDbContext _context;

    /// <summary>
    /// Инициализирует новый экземпляр репозитория EF Core.
    /// </summary>
    /// <param name="context">Контекст базы данных.</param>
    public EfProductRepository(ShopDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetAllAsync()
    {
        return await _context.Products
            .AsNoTracking()
            .OrderBy(product => product.Id)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(product => product.Id == id);
    }

    /// <inheritdoc />
    public async Task<Product> CreateAsync(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        product.CreatedAt = DateTime.UtcNow;

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        return product;
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        Product? existing = await _context.Products
            .FirstOrDefaultAsync(item => item.Id == product.Id);

        if (existing is null)
        {
            return false;
        }

        existing.Sku = product.Sku;
        existing.Name = product.Name;
        existing.CategoryId = product.CategoryId;
        existing.SupplierId = product.SupplierId;
        existing.Price = product.Price;
        existing.StockQuantity = product.StockQuantity;
        existing.IsActive = product.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int id)
    {
        Product? existing = await _context.Products
            .FirstOrDefaultAsync(product => product.Id == id);

        if (existing is null)
        {
            return false;
        }

        _context.Products.Remove(existing);
        await _context.SaveChangesAsync();
        return true;
    }
}
