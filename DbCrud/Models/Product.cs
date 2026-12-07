namespace Norbit.DbCrud.Models;

/// <summary>
/// Товар интернет-магазина.
/// </summary>
public sealed class Product
{
    /// <summary>
    /// Получает или задаёт уникальный идентификатор товара.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Получает или задаёт артикул (SKU) товара.
    /// </summary>
    public string Sku { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт наименование товара.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Получает или задаёт идентификатор категории.
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Получает или задаёт идентификатор поставщика (может отсутствовать).
    /// </summary>
    public int? SupplierId { get; set; }

    /// <summary>
    /// Получает или задаёт цену товара.
    /// </summary>
    public decimal Price { get; set; }

    /// <summary>
    /// Получает или задаёт остаток на складе.
    /// </summary>
    public int StockQuantity { get; set; }

    /// <summary>
    /// Получает или задаёт признак активности товара.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Получает или задаёт дату и время создания записи.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Получает или задаёт дату и время последнего изменения записи.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }
}
