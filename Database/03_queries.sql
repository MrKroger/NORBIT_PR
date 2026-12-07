-- ============================================================================
-- Задача B. Скрипт 3 из 4: обязательные SQL-запросы.
-- Каждый запрос снабжён комментарием, поясняющим, что он показывает.
-- Выполняется после 01_schema.sql и 02_seed.sql.
-- ============================================================================

USE ShopAnalytics;
GO

-- ----------------------------------------------------------------------------
-- 1. Выборка данных с фильтрацией по цене и сортировкой по убыванию.
--    Показывает товары дороже 5000 рублей, отсортированные по убыванию цены.
-- ----------------------------------------------------------------------------
SELECT
    p.Id,
    p.Sku,
    p.Name,
    p.Price,
    p.StockQuantity
FROM dbo.Products AS p
WHERE p.Price > 5000
ORDER BY p.Price DESC;
GO

-- ----------------------------------------------------------------------------
-- 2. Выборка с фильтрацией по дате и сортировкой по возрастанию.
--    Показывает заказы, созданные с 1 февраля 2026 года, по возрастанию даты.
-- ----------------------------------------------------------------------------
SELECT
    o.Id,
    o.CustomerId,
    o.OrderDate,
    o.Status
FROM dbo.Orders AS o
WHERE o.OrderDate >= '2026-02-01'
ORDER BY o.OrderDate ASC;
GO

-- ----------------------------------------------------------------------------
-- 3. UPDATE одной записи: повышение цены товара с проверкой результата.
-- ----------------------------------------------------------------------------
UPDATE dbo.Products
SET Price = 82990.00,
    UpdatedAt = SYSDATETIME()
WHERE Sku = N'SKU-EL-001';

SELECT Id, Sku, Name, Price, UpdatedAt
FROM dbo.Products
WHERE Sku = N'SKU-EL-001';
GO

-- ----------------------------------------------------------------------------
-- 4. DELETE записи с предварительной проверкой зависимостей.
--    Сначала убеждаемся, что на товар нет позиций заказа (в нашем примере
--    удаляем неактивный товар SKU-EL-007, который ни разу не продавался),
--    затем удаляем сам товар.
-- ----------------------------------------------------------------------------
-- Проверка зависимостей: сколько строк заказа ссылается на товар.
SELECT COUNT_BIG(*) AS RelatedOrderItems
FROM dbo.OrderItems AS oi
JOIN dbo.Products AS p ON p.Id = oi.ProductId
WHERE p.Sku = N'SKU-EL-007';

DELETE FROM dbo.Products
WHERE Sku = N'SKU-EL-007';

-- Проверка результата удаления.
SELECT Id, Sku, Name
FROM dbo.Products
WHERE Sku = N'SKU-EL-007';
GO

-- ----------------------------------------------------------------------------
-- 5. Выборка с группировкой и агрегатами.
--    По категориям: количество товаров, суммарный остаток, средняя цена.
-- ----------------------------------------------------------------------------
SELECT
    c.Name AS CategoryName,
    COUNT(p.Id) AS ProductCount,
    ISNULL(SUM(p.StockQuantity), 0) AS TotalStock,
    ISNULL(AVG(p.Price), 0) AS AveragePrice
FROM dbo.Categories AS c
LEFT JOIN dbo.Products AS p ON p.CategoryId = c.Id
GROUP BY c.Name
ORDER BY c.Name;
GO

-- ----------------------------------------------------------------------------
-- 6. INNER JOIN трёх таблиц (заказы - позиции - товары) с суммой по заказу.
--    Показывает итоговую сумму каждого заказа.
-- ----------------------------------------------------------------------------
SELECT
    o.Id AS OrderId,
    o.OrderDate,
    c.Email AS CustomerEmail,
    SUM(oi.Quantity * oi.UnitPrice) AS OrderTotal
FROM dbo.Orders AS o
JOIN dbo.Customers AS c ON c.Id = o.CustomerId
JOIN dbo.OrderItems AS oi ON oi.OrderId = o.Id
JOIN dbo.Products AS p ON p.Id = oi.ProductId
GROUP BY o.Id, o.OrderDate, c.Email
ORDER BY o.OrderDate;
GO

-- ----------------------------------------------------------------------------
-- 7. LEFT JOIN: товары без поставщика.
--    Показывает товары, у которых SupplierId равен NULL.
-- ----------------------------------------------------------------------------
SELECT
    p.Id,
    p.Sku,
    p.Name,
    p.Price,
    s.Name AS SupplierName
FROM dbo.Products AS p
LEFT JOIN dbo.Suppliers AS s ON s.Id = p.SupplierId
WHERE p.SupplierId IS NULL;
GO

-- ----------------------------------------------------------------------------
-- 8. RIGHT JOIN и пересечение/разность (INTERSECT / EXCEPT).
--    RIGHT JOIN: поставщики без товаров (правая таблица — поставщики).
-- ----------------------------------------------------------------------------
SELECT
    s.Id AS SupplierId,
    s.Name AS SupplierName,
    p.Id AS ProductId,
    p.Name AS ProductName
FROM dbo.Products AS p
RIGHT JOIN dbo.Suppliers AS s ON s.Id = p.SupplierId
WHERE p.Id IS NULL;
GO

-- Категории без товаров (EXCEPT — разность множеств).
SELECT c.Name AS EmptyCategory
FROM dbo.Categories AS c
EXCEPT
SELECT c.Name
FROM dbo.Categories AS c
JOIN dbo.Products AS p ON p.CategoryId = c.Id;
GO

-- Категории, в которых есть товары (INTERSECT — пересечение множеств).
SELECT c.Name AS NonEmptyCategory
FROM dbo.Categories AS c
INTERSECT
SELECT c.Name
FROM dbo.Categories AS c
JOIN dbo.Products AS p ON p.CategoryId = c.Id;
GO
