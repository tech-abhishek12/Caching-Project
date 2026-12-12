-- Idempotent: safe to run every time the application starts.

IF OBJECT_ID(N'dbo.Categories') IS NULL
CREATE TABLE dbo.Categories
(
    Id   INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name NVARCHAR(100)      NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE
);

IF OBJECT_ID(N'dbo.Products') IS NULL
CREATE TABLE dbo.Products
(
    Id         INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    CategoryId INT                NOT NULL CONSTRAINT FK_Products_Categories REFERENCES dbo.Categories (Id),
    Name       NVARCHAR(200)      NOT NULL,
    Price      DECIMAL(10, 2)     NOT NULL CONSTRAINT CK_Products_Price CHECK (Price > 0),
    Stock      INT                NOT NULL CONSTRAINT CK_Products_Stock CHECK (Stock >= 0),
    INDEX IX_Products_CategoryId (CategoryId)
);

IF OBJECT_ID(N'dbo.Orders') IS NULL
CREATE TABLE dbo.Orders
(
    Id           INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    CustomerName NVARCHAR(200)      NOT NULL,
    Total        DECIMAL(18, 2)     NOT NULL,
    CreatedAt    DATETIME2(3)       NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT SYSUTCDATETIME()
);

IF OBJECT_ID(N'dbo.OrderItems') IS NULL
CREATE TABLE dbo.OrderItems
(
    OrderId   INT            NOT NULL CONSTRAINT FK_OrderItems_Orders REFERENCES dbo.Orders (Id),
    ProductId INT            NOT NULL CONSTRAINT FK_OrderItems_Products REFERENCES dbo.Products (Id),
    Quantity  INT            NOT NULL CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    UnitPrice DECIMAL(10, 2) NOT NULL,
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderId, ProductId),
    INDEX IX_OrderItems_ProductId (ProductId)
);

-- Sample data, inserted only into an empty database.
IF NOT EXISTS (SELECT 1 FROM dbo.Categories)
BEGIN
    INSERT INTO dbo.Categories (Name)
    VALUES (N'Electronics'), (N'Books'), (N'Home');

    INSERT INTO dbo.Products (CategoryId, Name, Price, Stock)
    SELECT c.Id, p.Name, p.Price, p.Stock
    FROM (VALUES (N'Electronics', N'Wireless Mouse',      24.99, 100),
                 (N'Electronics', N'Mechanical Keyboard', 89.50,  40),
                 (N'Books',       N'SQL Fundamentals',    35.00,  25),
                 (N'Home',        N'Desk Lamp',           42.75,  15)) AS p (Category, Name, Price, Stock)
    JOIN dbo.Categories AS c ON c.Name = p.Category;
END;
