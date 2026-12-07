namespace Norbit.DbCrud.Abstractions;

using Norbit.DbCrud.Models;

/// <summary>
/// Репозиторий товаров.
/// </summary>
public interface IProductRepository
{
    /// <summary>
    /// Возвращает все товары.
    /// </summary>
    /// <returns>Список товаров.</returns>
    Task<IReadOnlyList<Product>> GetAllAsync();

    /// <summary>
    /// Возвращает товар по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор товара.</param>
    /// <returns>Товар или <c>null</c>, если он не найден.</returns>
    Task<Product?> GetByIdAsync(int id);

    /// <summary>
    /// Создаёт товар и возвращает его с присвоенным идентификатором.
    /// </summary>
    /// <param name="product">Создаваемый товар.</param>
    /// <returns>Созданный товар.</returns>
    Task<Product> CreateAsync(Product product);

    /// <summary>
    /// Обновляет существующий товар.
    /// </summary>
    /// <param name="product">Товар с обновлёнными данными.</param>
    /// <returns><c>true</c>, если товар был обновлён.</returns>
    Task<bool> UpdateAsync(Product product);

    /// <summary>
    /// Удаляет товар по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор товара.</param>
    /// <returns><c>true</c>, если товар был удалён.</returns>
    Task<bool> DeleteAsync(int id);
}
