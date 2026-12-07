namespace Norbit.DbCrud.Ado;

using System.Globalization;
using Microsoft.Data.SqlClient;
using Norbit.DbCrud.Abstractions;
using Norbit.DbCrud.Models;

/// <summary>
/// Репозиторий товаров на основе ADO.NET (Microsoft.Data.SqlClient).
/// </summary>
public sealed class AdoProductRepository : IProductRepository
{
    private readonly string _connectionString;

    /// <summary>
    /// Инициализирует новый экземпляр репозитория ADO.NET.
    /// </summary>
    /// <param name="connectionString">Строка подключения к SQL Server.</param>
    public AdoProductRepository(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetAllAsync()
    {
        const string sql =
            """
            SELECT Id, Sku, Name, CategoryId, SupplierId, Price, StockQuantity, IsActive, CreatedAt, UpdatedAt
            FROM dbo.Products
            ORDER BY Id;
            """;

        await using SqlConnection connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using SqlCommand command = new SqlCommand(sql, connection);

        List<Product> products = new List<Product>();
        await using SqlDataReader reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            products.Add(ReadProduct(reader));
        }

        return products;
    }

    /// <inheritdoc />
    public async Task<Product?> GetByIdAsync(int id)
    {
        const string sql =
            """
            SELECT Id, Sku, Name, CategoryId, SupplierId, Price, StockQuantity, IsActive, CreatedAt, UpdatedAt
            FROM dbo.Products
            WHERE Id = @Id;
            """;

        await using SqlConnection connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Id", id));

        await using SqlDataReader reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return ReadProduct(reader);
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<Product> CreateAsync(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        const string sql =
            """
            INSERT INTO dbo.Products (Sku, Name, CategoryId, SupplierId, Price, StockQuantity, IsActive, CreatedAt)
            VALUES (@Sku, @Name, @CategoryId, @SupplierId, @Price, @StockQuantity, @IsActive, @CreatedAt);
            SELECT CAST(SCOPE_IDENTITY() AS int);
            """;

        product.CreatedAt = DateTime.UtcNow;

        await using SqlConnection connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Sku", product.Sku));
        command.Parameters.Add(new SqlParameter("@Name", product.Name));
        command.Parameters.Add(new SqlParameter("@CategoryId", product.CategoryId));
        command.Parameters.Add(new SqlParameter("@SupplierId", (object?)product.SupplierId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@Price", product.Price));
        command.Parameters.Add(new SqlParameter("@StockQuantity", product.StockQuantity));
        command.Parameters.Add(new SqlParameter("@IsActive", product.IsActive));
        command.Parameters.Add(new SqlParameter("@CreatedAt", product.CreatedAt));

        int newId = Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        product.Id = newId;
        return product;
    }

    /// <inheritdoc />
    public async Task<bool> UpdateAsync(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        const string sql =
            """
            UPDATE dbo.Products
            SET Sku = @Sku,
                Name = @Name,
                CategoryId = @CategoryId,
                SupplierId = @SupplierId,
                Price = @Price,
                StockQuantity = @StockQuantity,
                IsActive = @IsActive,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id;
            """;

        product.UpdatedAt = DateTime.UtcNow;

        await using SqlConnection connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Id", product.Id));
        command.Parameters.Add(new SqlParameter("@Sku", product.Sku));
        command.Parameters.Add(new SqlParameter("@Name", product.Name));
        command.Parameters.Add(new SqlParameter("@CategoryId", product.CategoryId));
        command.Parameters.Add(new SqlParameter("@SupplierId", (object?)product.SupplierId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@Price", product.Price));
        command.Parameters.Add(new SqlParameter("@StockQuantity", product.StockQuantity));
        command.Parameters.Add(new SqlParameter("@IsActive", product.IsActive));
        command.Parameters.Add(new SqlParameter("@UpdatedAt", product.UpdatedAt));

        int affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(int id)
    {
        const string sql = "DELETE FROM dbo.Products WHERE Id = @Id;";

        await using SqlConnection connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@Id", id));

        int affectedRows = await command.ExecuteNonQueryAsync();
        return affectedRows > 0;
    }

    private static Product ReadProduct(SqlDataReader reader)
    {
        return new Product
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Sku = reader.GetString(reader.GetOrdinal("Sku")),
            Name = reader.GetString(reader.GetOrdinal("Name")),
            CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId")),
            SupplierId = reader.IsDBNull(reader.GetOrdinal("SupplierId"))
                ? null
                : reader.GetInt32(reader.GetOrdinal("SupplierId")),
            Price = reader.GetDecimal(reader.GetOrdinal("Price")),
            StockQuantity = reader.GetInt32(reader.GetOrdinal("StockQuantity")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            UpdatedAt = reader.IsDBNull(reader.GetOrdinal("UpdatedAt"))
                ? null
                : reader.GetDateTime(reader.GetOrdinal("UpdatedAt"))
        };
    }
}
