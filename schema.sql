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
