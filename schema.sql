-- NexaMart POS - relational schema (SQLite). Executed on first run by Database.Initialize().
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Categories (
    Id   INTEGER PRIMARY KEY,
    Name TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS Products (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    Name         TEXT    NOT NULL,
    Sku          TEXT    NOT NULL UNIQUE,
    CategoryId   INTEGER NOT NULL REFERENCES Categories(Id),
    Price        REAL    NOT NULL CHECK (Price >= 0),
    Cost         REAL    NOT NULL CHECK (Cost >= 0),
    StockLevel   INTEGER NOT NULL DEFAULT 0 CHECK (StockLevel >= 0),
    ReorderLevel INTEGER NOT NULL DEFAULT 5 CHECK (ReorderLevel >= 0),
    ImageKey     TEXT    NOT NULL DEFAULT 'product'
);

CREATE TABLE IF NOT EXISTS Customers (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Name      TEXT NOT NULL,
    Phone     TEXT NOT NULL DEFAULT '',
    Email     TEXT NOT NULL DEFAULT '',
    CreatedAt TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Sales (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    InvoiceNo     TEXT    NOT NULL UNIQUE,
    CustomerId    INTEGER NOT NULL REFERENCES Customers(Id),
    SaleDate      TEXT    NOT NULL,
    SubTotal      REAL    NOT NULL,
    Tax           REAL    NOT NULL DEFAULT 0,
    Discount      REAL    NOT NULL DEFAULT 0,
    Total         REAL    NOT NULL,
    PaymentMethod TEXT    NOT NULL,
    Cashier       TEXT    NOT NULL DEFAULT 'Admin'
);

CREATE TABLE IF NOT EXISTS SaleItems (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId      INTEGER NOT NULL REFERENCES Sales(Id) ON DELETE CASCADE,
    ProductId   INTEGER NOT NULL REFERENCES Products(Id),
    ProductName TEXT    NOT NULL,
    UnitPrice   REAL    NOT NULL,
    Quantity    INTEGER NOT NULL CHECK (Quantity > 0),
    LineTotal   REAL    NOT NULL
);

CREATE TABLE IF NOT EXISTS StockMovements (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductId INTEGER NOT NULL REFERENCES Products(Id),
    Change    INTEGER NOT NULL,
    Reason    TEXT    NOT NULL,
    Reference TEXT    NOT NULL DEFAULT '',
    CreatedAt TEXT    NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_products_category ON Products(CategoryId);
CREATE INDEX IF NOT EXISTS idx_sales_date        ON Sales(SaleDate);
CREATE INDEX IF NOT EXISTS idx_saleitems_sale    ON SaleItems(SaleId);
CREATE INDEX IF NOT EXISTS idx_movements_product ON StockMovements(ProductId);

-- ---------------------------------------------------------------------------
-- POS checkout, split payments, held sales and local shop identity.
-- These statements are idempotent so an existing database is upgraded in place
-- on the next launch without losing any sales or stock history.
-- ---------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS Settings (
    Key   TEXT PRIMARY KEY,
    Value TEXT NOT NULL
);

INSERT OR IGNORE INTO Settings(Key, Value) VALUES
    ('ShopName',        'NexaMart'),
    ('TaxId',           '00000000'),
    ('Address',         'Nairobi, Kenya'),
    ('Phone',           '+254 700 000 000'),
    ('CurrencySymbol',  'KSh'),
    ('CurrencyCode',    'KES'),
    ('TaxRate',         '0.16'),
    ('PaymentMethods',  'Cash,Mobile Money,Card,Bank Transfer'),
    ('ReceiptFooter',   'Thank You'),
    ('LoyaltyPointValue', '1');

CREATE TABLE IF NOT EXISTS Payments (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId    INTEGER NOT NULL REFERENCES Sales(Id) ON DELETE CASCADE,
    Method    TEXT    NOT NULL,
    Amount    REAL    NOT NULL CHECK (Amount >= 0),
    Tendered  REAL    NOT NULL DEFAULT 0,
    Change    REAL    NOT NULL DEFAULT 0,
    Reference TEXT    NOT NULL DEFAULT '',
    CreatedAt TEXT    NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_payments_sale ON Payments(SaleId);
CREATE INDEX IF NOT EXISTS idx_payments_method ON Payments(Method);

CREATE TABLE IF NOT EXISTS HeldSales (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    HeldReference TEXT    NOT NULL UNIQUE,
    CustomerId    INTEGER NOT NULL REFERENCES Customers(Id),
    Cashier       TEXT    NOT NULL,
    HeldAt        TEXT    NOT NULL,
    SubTotal      REAL    NOT NULL DEFAULT 0,
    Discount      REAL    NOT NULL DEFAULT 0,
    Tax           REAL    NOT NULL DEFAULT 0,
    Total         REAL    NOT NULL DEFAULT 0,
    Note          TEXT    NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS HeldSaleItems (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    HeldSaleId  INTEGER NOT NULL REFERENCES HeldSales(Id) ON DELETE CASCADE,
    ProductId   INTEGER NOT NULL REFERENCES Products(Id),
    ProductName TEXT    NOT NULL,
    UnitPrice   REAL    NOT NULL,
    Quantity    INTEGER NOT NULL CHECK (Quantity > 0),
    LineTotal   REAL    NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_held_items ON HeldSaleItems(HeldSaleId);

CREATE TABLE IF NOT EXISTS StockOverrides (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId      INTEGER NOT NULL REFERENCES Sales(Id) ON DELETE CASCADE,
    ProductId   INTEGER NOT NULL REFERENCES Products(Id),
    Available   INTEGER NOT NULL,
    Quantity    INTEGER NOT NULL,
    Shortfall   INTEGER NOT NULL,
    ApprovedBy  TEXT    NOT NULL,
    Reason      TEXT    NOT NULL DEFAULT '',
    CreatedAt   TEXT    NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_stock_overrides_sale ON StockOverrides(SaleId);

CREATE TABLE IF NOT EXISTS LoyaltyCards (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerId INTEGER NOT NULL REFERENCES Customers(Id) ON DELETE CASCADE,
    Number      TEXT    NOT NULL UNIQUE,
    Points      INTEGER NOT NULL DEFAULT 0,
    TotalSpent REAL    NOT NULL DEFAULT 0,
    CreatedAt  TEXT    NOT NULL,
    UpdatedAt  TEXT    NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_loyalty_customer ON LoyaltyCards(CustomerId);

-- One row per payment method for every sale. Older sales (created before the
-- Payments table existed) fall back to their single Sales.PaymentMethod value.
DROP VIEW IF EXISTS vSalePayments;
CREATE VIEW vSalePayments AS
    SELECT p.SaleId, s.SaleDate, p.Method, p.Amount
      FROM Payments p
      JOIN Sales s ON s.Id = p.SaleId
    UNION ALL
    SELECT s.Id, s.SaleDate, s.PaymentMethod, s.Total
      FROM Sales s
     WHERE NOT EXISTS (SELECT 1 FROM Payments p WHERE p.SaleId = s.Id);

