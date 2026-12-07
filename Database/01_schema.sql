-- ============================================================================
-- Задача B. Проектирование реляционной БД
-- Предметная область: интернет-магазин
-- Скрипт 1 из 4: создание базы данных, таблиц, ограничений, связей и индексов
--
-- Скрипт идемпотентен: в начале удаляются существующие объекты (DROP IF EXISTS).
-- СУБД: Microsoft SQL Server (LocalDB / Developer Edition).
-- Порядок применения: 01_schema.sql -> 02_seed.sql -> 03_queries.sql.
-- ============================================================================

-- База данных создаётся отдельным пакетом, чтобы команда CREATE DATABASE
-- не попала в один пакет с операторами USE и DDL.
IF DB_ID(N'ShopAnalytics') IS NULL
BEGIN
    CREATE DATABASE ShopAnalytics;
END;
GO

USE ShopAnalytics;
GO

-- ----------------------------------------------------------------------------
-- Удаление существующих таблиц в порядке, обратном зависимостям внешних ключей.
-- ----------------------------------------------------------------------------
DROP TABLE IF EXISTS dbo.OrderItems;
DROP TABLE IF EXISTS dbo.Orders;
DROP TABLE IF EXISTS dbo.Products;
DROP TABLE IF EXISTS dbo.Categories;
DROP TABLE IF EXISTS dbo.Suppliers;
DROP TABLE IF EXISTS dbo.Customers;

-- Служебная таблица SSMS «Database Diagrams» не относится к модели данных
-- задания: если она осталась от прошлых сеансов, убираем её, чтобы в списке
-- таблиц были только шесть таблиц предметной области.
DROP TABLE IF EXISTS dbo.sysdiagrams;
GO

-- ----------------------------------------------------------------------------
-- Справочник категорий товаров.
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Categories
(
    Id          INT IDENTITY(1, 1) NOT NULL
        CONSTRAINT PK_Categories PRIMARY KEY,
    Name        NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    CreatedAt   DATETIME2(0) NOT NULL
        CONSTRAINT DF_Categories_CreatedAt DEFAULT SYSDATETIME()
);
GO

-- Уникальный индекс на наименовании категории: название — это естественный
-- бизнес-ключ, по которому категорию ищут и на который ссылаются в UI.
-- Обоснование и минусы см. в README.md.
CREATE UNIQUE INDEX UX_Categories_Name
    ON dbo.Categories (Name);
GO

-- ----------------------------------------------------------------------------
-- Справочник поставщиков.
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Suppliers
(
    Id        INT IDENTITY(1, 1) NOT NULL
        CONSTRAINT PK_Suppliers PRIMARY KEY,
    Name      NVARCHAR(150) NOT NULL,
    Rating    DECIMAL(3, 2) NOT NULL
        CONSTRAINT CK_Suppliers_Rating CHECK (Rating >= 0 AND Rating <= 5),
    IsActive  BIT NOT NULL
        CONSTRAINT DF_Suppliers_IsActive DEFAULT 1,
    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_Suppliers_CreatedAt DEFAULT SYSDATETIME()
);
GO

-- ----------------------------------------------------------------------------
-- Товары.
--   CategoryId -> Categories.Id   (1:N, удаление запрещено)
--   SupplierId -> Suppliers.Id    (1:N, допускается NULL — товар без поставщика)
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Products
(
    Id            INT IDENTITY(1, 1) NOT NULL
        CONSTRAINT PK_Products PRIMARY KEY,
    Sku           NVARCHAR(50) NOT NULL,
    Name          NVARCHAR(200) NOT NULL,
    CategoryId    INT NOT NULL,
    SupplierId    INT NULL,
    Price         DECIMAL(18, 2) NOT NULL
        CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    StockQuantity INT NOT NULL
        CONSTRAINT CK_Products_StockQuantity CHECK (StockQuantity >= 0),
    IsActive      BIT NOT NULL
        CONSTRAINT DF_Products_IsActive DEFAULT 1,
    CreatedAt     DATETIME2(0) NOT NULL
        CONSTRAINT DF_Products_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedAt     DATETIME2(0) NULL,

    CONSTRAINT FK_Products_Categories
        FOREIGN KEY (CategoryId) REFERENCES dbo.Categories (Id)
        ON DELETE NO ACTION,
    CONSTRAINT FK_Products_Suppliers
        FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers (Id)
        ON DELETE NO ACTION
);
GO

-- Уникальный индекс на артикуле товара (SKU): артикул должен быть уникальным
-- в каталоге и используется как стабильный ключ при импорте/интеграциях.
CREATE UNIQUE INDEX UX_Products_Sku
    ON dbo.Products (Sku);
GO

-- Дополнительный индекс на внешнем ключе CategoryId ускоряет выборки
-- «товары категории» и соединение Products - Categories.
CREATE INDEX IX_Products_CategoryId
    ON dbo.Products (CategoryId);
GO

-- ----------------------------------------------------------------------------
-- Клиенты.
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Customers
(
    Id        INT IDENTITY(1, 1) NOT NULL
        CONSTRAINT PK_Customers PRIMARY KEY,
    Email     NVARCHAR(200) NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    LastName  NVARCHAR(100) NOT NULL,
    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_Customers_CreatedAt DEFAULT SYSDATETIME()
);
GO

CREATE UNIQUE INDEX UX_Customers_Email
    ON dbo.Customers (Email);
GO

-- ----------------------------------------------------------------------------
-- Заказы.
--   CustomerId -> Customers.Id (1:N)
--   Первичный ключ — uniqueidentifier (NEWSEQUENTIALID), чтобы тип
--   uniqueidentifier реально использовался в схеме.
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.Orders
(
    Id         UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_Orders PRIMARY KEY
        CONSTRAINT DF_Orders_Id DEFAULT NEWSEQUENTIALID(),
    CustomerId INT NOT NULL,
    OrderDate  DATETIME2(0) NOT NULL
        CONSTRAINT DF_Orders_OrderDate DEFAULT SYSDATETIME(),
    Status     NVARCHAR(50) NOT NULL
        CONSTRAINT DF_Orders_Status DEFAULT N'New',

    CONSTRAINT FK_Orders_Customers
        FOREIGN KEY (CustomerId) REFERENCES dbo.Customers (Id)
        ON DELETE NO ACTION
);
GO

CREATE INDEX IX_Orders_CustomerId
    ON dbo.Orders (CustomerId);
GO

CREATE INDEX IX_Orders_OrderDate
    ON dbo.Orders (OrderDate);
GO

-- ----------------------------------------------------------------------------
-- Позиции заказа.
--   OrderId   -> Orders.Id    (1:N, каскадное удаление)
--   ProductId -> Products.Id  (1:N)
--   Пара «заказ - товар» через эту таблицу даёт связь N:N между Orders и Products.
-- ----------------------------------------------------------------------------
CREATE TABLE dbo.OrderItems
(
    Id        INT IDENTITY(1, 1) NOT NULL
        CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId   UNIQUEIDENTIFIER NOT NULL,
    ProductId INT NOT NULL,
    Quantity  INT NOT NULL
        CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    UnitPrice DECIMAL(18, 2) NOT NULL
        CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0),

    CONSTRAINT FK_OrderItems_Orders
        FOREIGN KEY (OrderId) REFERENCES dbo.Orders (Id)
        ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_Products
        FOREIGN KEY (ProductId) REFERENCES dbo.Products (Id)
        ON DELETE NO ACTION
);
GO

CREATE INDEX IX_OrderItems_OrderId
    ON dbo.OrderItems (OrderId);
GO

CREATE INDEX IX_OrderItems_ProductId
    ON dbo.OrderItems (ProductId);
GO

