/* =====================================================================
   Touch Screen Ordering - table creation script
   Database: touchscreen-app-db-local (SQL Server)

   Safe to run more than once: each table is created only if missing.
   Run:  sqlcmd -S localhost -E -C -d touchscreen-app-db-local -i 01_create_tables.sql
   ===================================================================== */

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

/* ---------------------------------------------------------------------
   MENU
   Ids are short text keys ("smash", "large") matching Models/Catalog.cs
   --------------------------------------------------------------------- */

-- Menu tabs: Popular, Burgers, Bowls...
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
CREATE TABLE dbo.Categories
(
    CategoryId   NVARCHAR(32)  NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name         NVARCHAR(60)  NOT NULL,
    SortOrder    INT           NOT NULL CONSTRAINT DF_Categories_SortOrder DEFAULT (0),
    IsActive     BIT           NOT NULL CONSTRAINT DF_Categories_IsActive  DEFAULT (1)
);
GO

-- Dishes / products on the menu
IF OBJECT_ID(N'dbo.Dishes', N'U') IS NULL
CREATE TABLE dbo.Dishes
(
    DishId           NVARCHAR(32)   NOT NULL CONSTRAINT PK_Dishes PRIMARY KEY,
    Name             NVARCHAR(80)   NOT NULL,
    Description      NVARCHAR(200)  NOT NULL CONSTRAINT DF_Dishes_Description DEFAULT (N''),
    LongDescription  NVARCHAR(1000) NULL,
    Allergens        NVARCHAR(200)  NULL,
    Price            DECIMAL(10,2)  NOT NULL CONSTRAINT CK_Dishes_Price CHECK (Price >= 0),
    Tag              NVARCHAR(40)   NOT NULL CONSTRAINT DF_Dishes_Tag DEFAULT (N''),   -- "Best seller", "New"...
    HasExtras        BIT            NOT NULL CONSTRAINT DF_Dishes_HasExtras   DEFAULT (0),
    ImagePath        NVARCHAR(260)  NULL,
    SortOrder        INT            NOT NULL CONSTRAINT DF_Dishes_SortOrder   DEFAULT (0),
    IsAvailable      BIT            NOT NULL CONSTRAINT DF_Dishes_IsAvailable DEFAULT (1), -- sold out = 0
    CreatedAt        DATETIME2(0)   NOT NULL CONSTRAINT DF_Dishes_CreatedAt   DEFAULT (SYSDATETIME())
);
GO

-- A dish can be in several categories (e.g. "popular" + "burgers")
IF OBJECT_ID(N'dbo.DishCategories', N'U') IS NULL
CREATE TABLE dbo.DishCategories
(
    DishId      NVARCHAR(32) NOT NULL CONSTRAINT FK_DishCategories_Dishes     REFERENCES dbo.Dishes(DishId)         ON DELETE CASCADE,
    CategoryId  NVARCHAR(32) NOT NULL CONSTRAINT FK_DishCategories_Categories REFERENCES dbo.Categories(CategoryId) ON DELETE CASCADE,
    SortOrder   INT          NOT NULL CONSTRAINT DF_DishCategories_SortOrder DEFAULT (0),
    CONSTRAINT PK_DishCategories PRIMARY KEY (DishId, CategoryId)
);
GO

-- Size choices: Regular (+0), Large (+2.00)
IF OBJECT_ID(N'dbo.Sizes', N'U') IS NULL
CREATE TABLE dbo.Sizes
(
    SizeId      NVARCHAR(32)  NOT NULL CONSTRAINT PK_Sizes PRIMARY KEY,
    Name        NVARCHAR(60)  NOT NULL,
    PriceAdd    DECIMAL(10,2) NOT NULL CONSTRAINT DF_Sizes_PriceAdd DEFAULT (0) CONSTRAINT CK_Sizes_PriceAdd CHECK (PriceAdd >= 0),
    SortOrder   INT           NOT NULL CONSTRAINT DF_Sizes_SortOrder DEFAULT (0),
    IsActive    BIT           NOT NULL CONSTRAINT DF_Sizes_IsActive  DEFAULT (1)
);
GO

-- Extras / modifiers: Extra cheese, Bacon, No onion...
IF OBJECT_ID(N'dbo.Extras', N'U') IS NULL
CREATE TABLE dbo.Extras
(
    ExtraId     NVARCHAR(32)  NOT NULL CONSTRAINT PK_Extras PRIMARY KEY,
    Name        NVARCHAR(60)  NOT NULL,
    Price       DECIMAL(10,2) NOT NULL CONSTRAINT DF_Extras_Price DEFAULT (0) CONSTRAINT CK_Extras_Price CHECK (Price >= 0),
    SortOrder   INT           NOT NULL CONSTRAINT DF_Extras_SortOrder DEFAULT (0),
    IsActive    BIT           NOT NULL CONSTRAINT DF_Extras_IsActive  DEFAULT (1)
);
GO

-- "Complete your meal" suggestions on the cart screen
IF OBJECT_ID(N'dbo.Upsells', N'U') IS NULL
CREATE TABLE dbo.Upsells
(
    DishId     NVARCHAR(32) NOT NULL CONSTRAINT PK_Upsells PRIMARY KEY
                            CONSTRAINT FK_Upsells_Dishes REFERENCES dbo.Dishes(DishId) ON DELETE CASCADE,
    SortOrder  INT          NOT NULL CONSTRAINT DF_Upsells_SortOrder DEFAULT (0)
);
GO

/* ---------------------------------------------------------------------
   ORDERS
   Names and prices are copied onto the order lines, so old orders stay
   correct even if the menu changes later.
   --------------------------------------------------------------------- */

-- One row per placed order. OrderNumber is the number shown to the customer.
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
CREATE TABLE dbo.Orders
(
    OrderId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    OrderNumber    INT            NOT NULL,
    DineOption     NVARCHAR(10)   NOT NULL CONSTRAINT CK_Orders_DineOption CHECK (DineOption IN (N'EatHere', N'TakeAway')),
    Subtotal       DECIMAL(10,2)  NOT NULL,
    TaxRate        DECIMAL(5,4)   NOT NULL,
    Tax            DECIMAL(10,2)  NOT NULL,
    Total          DECIMAL(10,2)  NOT NULL,
    PaymentMethod  NVARCHAR(30)   NOT NULL,   -- "Card", "Cash"...
    Status         NVARCHAR(20)   NOT NULL CONSTRAINT DF_Orders_Status DEFAULT (N'Paid')
                                  CONSTRAINT CK_Orders_Status CHECK (Status IN (N'AwaitingPayment', N'Paid', N'Preparing', N'Ready', N'Collected', N'Cancelled')),
    KioskId        NVARCHAR(40)   NULL,
    CreatedAt      DATETIME2(0)   NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT (SYSDATETIME()),
    CONSTRAINT CK_Orders_Total CHECK (Total = Subtotal + Tax)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_CreatedAt' AND object_id = OBJECT_ID(N'dbo.Orders'))
    CREATE INDEX IX_Orders_CreatedAt ON dbo.Orders (CreatedAt) INCLUDE (OrderNumber, Status, Total);
GO

-- Items in an order (matches CartLine)
IF OBJECT_ID(N'dbo.OrderLines', N'U') IS NULL
CREATE TABLE dbo.OrderLines
(
    OrderLineId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderLines PRIMARY KEY,
    OrderId      INT            NOT NULL CONSTRAINT FK_OrderLines_Orders REFERENCES dbo.Orders(OrderId) ON DELETE CASCADE,
    DishId       NVARCHAR(32)   NOT NULL CONSTRAINT FK_OrderLines_Dishes REFERENCES dbo.Dishes(DishId),
    DishName     NVARCHAR(80)   NOT NULL,  -- copied at time of order
    SizeId       NVARCHAR(32)   NOT NULL CONSTRAINT FK_OrderLines_Sizes  REFERENCES dbo.Sizes(SizeId),
    Detail       NVARCHAR(300)  NOT NULL CONSTRAINT DF_OrderLines_Detail DEFAULT (N''), -- "Large · Extra cheese"
    UnitPrice    DECIMAL(10,2)  NOT NULL CONSTRAINT CK_OrderLines_UnitPrice CHECK (UnitPrice >= 0),
    Qty          INT            NOT NULL CONSTRAINT CK_OrderLines_Qty CHECK (Qty BETWEEN 1 AND 20),
    LineTotal    AS (UnitPrice * Qty) PERSISTED
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_OrderLines_OrderId' AND object_id = OBJECT_ID(N'dbo.OrderLines'))
    CREATE INDEX IX_OrderLines_OrderId ON dbo.OrderLines (OrderId);
GO

-- Extras chosen on each order line
IF OBJECT_ID(N'dbo.OrderLineExtras', N'U') IS NULL
CREATE TABLE dbo.OrderLineExtras
(
    OrderLineId  INT           NOT NULL CONSTRAINT FK_OrderLineExtras_OrderLines REFERENCES dbo.OrderLines(OrderLineId) ON DELETE CASCADE,
    ExtraId      NVARCHAR(32)  NOT NULL CONSTRAINT FK_OrderLineExtras_Extras     REFERENCES dbo.Extras(ExtraId),
    ExtraName    NVARCHAR(60)  NOT NULL,  -- copied at time of order
    Price        DECIMAL(10,2) NOT NULL,  -- copied at time of order
    CONSTRAINT PK_OrderLineExtras PRIMARY KEY (OrderLineId, ExtraId)
);
GO

/* ---------------------------------------------------------------------
   SETTINGS - key/value store (tax rate, next order number...)
   --------------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.Settings', N'U') IS NULL
CREATE TABLE dbo.Settings
(
    SettingKey    NVARCHAR(50)  NOT NULL CONSTRAINT PK_Settings PRIMARY KEY,
    SettingValue  NVARCHAR(200) NOT NULL
);
GO

-- Customer-facing order numbers (starts at 127 like AppState.NextOrderNumber)
IF OBJECT_ID(N'dbo.OrderNumberSeq', N'SO') IS NULL
    CREATE SEQUENCE dbo.OrderNumberSeq AS INT START WITH 127 INCREMENT BY 1;
GO

IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Orders_OrderNumber')
    ALTER TABLE dbo.Orders ADD CONSTRAINT DF_Orders_OrderNumber DEFAULT (NEXT VALUE FOR dbo.OrderNumberSeq) FOR OrderNumber;
GO

-- Upgrade: databases created before 'AwaitingPayment' existed (pay-at-counter orders)
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE name = N'CK_Orders_Status' AND definition NOT LIKE N'%AwaitingPayment%')
BEGIN
    ALTER TABLE dbo.Orders DROP CONSTRAINT CK_Orders_Status;
    ALTER TABLE dbo.Orders ADD CONSTRAINT CK_Orders_Status
        CHECK (Status IN (N'AwaitingPayment', N'Paid', N'Preparing', N'Ready', N'Collected', N'Cancelled'));
    PRINT 'Orders.Status: added AwaitingPayment.';
END
GO

-- Upgrade: Mongolian wording for the menu. NULL = the kiosk shows the English text in both languages.
IF COL_LENGTH(N'dbo.Categories', N'NameMn') IS NULL
    ALTER TABLE dbo.Categories ADD NameMn NVARCHAR(60) NULL;
IF COL_LENGTH(N'dbo.Sizes', N'NameMn') IS NULL
    ALTER TABLE dbo.Sizes ADD NameMn NVARCHAR(60) NULL;
IF COL_LENGTH(N'dbo.Extras', N'NameMn') IS NULL
    ALTER TABLE dbo.Extras ADD NameMn NVARCHAR(60) NULL;
IF COL_LENGTH(N'dbo.Dishes', N'NameMn') IS NULL
    ALTER TABLE dbo.Dishes ADD
        NameMn             NVARCHAR(80)   NULL,
        DescriptionMn      NVARCHAR(200)  NULL,
        LongDescriptionMn  NVARCHAR(1000) NULL,
        AllergensMn        NVARCHAR(200)  NULL,
        TagMn              NVARCHAR(40)   NULL;
GO

PRINT 'Tables created / verified.';
GO
