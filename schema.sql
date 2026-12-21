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
    Cashier       TEXT    NOT NULL DEFAULT 'Admin',
    RegisterId    INTEGER NOT NULL DEFAULT 1,
    ShiftId       INTEGER NOT NULL DEFAULT 0,
    Status        TEXT    NOT NULL DEFAULT 'Completed',
    RefundedTotal REAL    NOT NULL DEFAULT 0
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
    ('Locale',          'en-KE'),
    ('CurrencySymbol',  'KSh'),
    ('CurrencyCode',    'KES'),
    ('TaxRate',         '0.16'),
    ('PaymentMethods',  'Cash,Mobile Money,Card,EBT/SNAP,Store Credit,Bank Transfer'),
    ('ReceiptFooter',   'Thank You'),
    ('LoyaltyPointValue', '1');

CREATE TABLE IF NOT EXISTS Users (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Username    TEXT    NOT NULL UNIQUE,
    DisplayName TEXT    NOT NULL DEFAULT '',
    PinHash     TEXT    NOT NULL,
    Role        TEXT    NOT NULL DEFAULT 'Cashier',
    IsActive    INTEGER NOT NULL DEFAULT 1,
    LastLoginAt TEXT    NOT NULL DEFAULT '',
    CreatedAt   TEXT    NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_users_username ON Users(Username);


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
    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
    HeldSaleId     INTEGER NOT NULL REFERENCES HeldSales(Id) ON DELETE CASCADE,
    ProductId      INTEGER NOT NULL REFERENCES Products(Id),
    ProductName    TEXT    NOT NULL,
    UnitPrice      REAL    NOT NULL,
    Quantity       INTEGER NOT NULL CHECK (Quantity > 0),
    LineTotal      REAL    NOT NULL,
    Discount       REAL    NOT NULL DEFAULT 0,
    Tax            REAL    NOT NULL DEFAULT 0,
    Deposit        REAL    NOT NULL DEFAULT 0,
    UnitDeposit    REAL    NOT NULL DEFAULT 0,
    PromoName      TEXT    NOT NULL DEFAULT '',
    CostAtSale     REAL    NOT NULL DEFAULT 0,
    TaxCategoryId  INTEGER NOT NULL DEFAULT 1,
    IsAgeRestricted INTEGER NOT NULL DEFAULT 0,
    MinAge         INTEGER NOT NULL DEFAULT 0,
    IsSnapEligible INTEGER NOT NULL DEFAULT 1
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

CREATE TABLE IF NOT EXISTS Departments (
    Id   INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT NOT NULL UNIQUE
);

INSERT OR IGNORE INTO Departments(Id, Name) VALUES
    (1, 'Grocery'), (2, 'Beverages'), (3, 'Snacks'), (4, 'Dairy'),
    (5, 'Household'), (6, 'Personal Care'), (7, 'Alcohol'), (8, 'Tobacco');

CREATE TABLE IF NOT EXISTS TaxCategories (
    Id       INTEGER PRIMARY KEY AUTOINCREMENT,
    Name     TEXT NOT NULL UNIQUE,
    Rate     REAL NOT NULL DEFAULT 0,
    IsDeposit INTEGER NOT NULL DEFAULT 0
);

INSERT OR IGNORE INTO TaxCategories(Id, Name, Rate, IsDeposit) VALUES
    (1, 'Standard', 0.16, 0),
    (2, 'Grocery (Non-taxable)', 0.00, 0),
    (3, 'Prepared Food', 0.16, 0),
    (4, 'Alcohol', 0.16, 0),
    (5, 'Tobacco', 0.16, 0),
    (6, 'Bottle Deposit', 0.00, 1);

CREATE TABLE IF NOT EXISTS Registers (
    Id       INTEGER PRIMARY KEY AUTOINCREMENT,
    Name     TEXT NOT NULL,
    Location TEXT NOT NULL DEFAULT '',
    IsActive INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS Shifts (
    Id            INTEGER PRIMARY KEY AUTOINCREMENT,
    RegisterId    INTEGER NOT NULL REFERENCES Registers(Id),
    Cashier       TEXT NOT NULL,
    OpenedAt      TEXT NOT NULL,
    ClosedAt      TEXT,
    OpeningFloat  REAL NOT NULL DEFAULT 0,
    ClosingCash   REAL NOT NULL DEFAULT 0,
    ExpectedCash  REAL NOT NULL DEFAULT 0,
    Status        TEXT NOT NULL DEFAULT 'Open', -- Open, Closed
    Notes         TEXT NOT NULL DEFAULT ''
);

CREATE INDEX IF NOT EXISTS idx_shifts_register ON Shifts(RegisterId);
CREATE INDEX IF NOT EXISTS idx_shifts_status ON Shifts(Status);

CREATE TABLE IF NOT EXISTS CashDrawerEvents (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    ShiftId   INTEGER NOT NULL REFERENCES Shifts(Id),
    Type      TEXT NOT NULL, -- Open, PaidIn, PaidOut, Drop, NoSale, Close
    Amount    REAL NOT NULL DEFAULT 0,
    Reason    TEXT NOT NULL DEFAULT '',
    Cashier   TEXT NOT NULL,
    CreatedAt TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_drawer_shift ON CashDrawerEvents(ShiftId);

CREATE TABLE IF NOT EXISTS AuditLog (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Entity    TEXT NOT NULL,
    EntityId  TEXT NOT NULL DEFAULT '',
    Action    TEXT NOT NULL,
    Actor     TEXT NOT NULL,
    RegisterId INTEGER NOT NULL DEFAULT 0,
    BeforeJson TEXT NOT NULL DEFAULT '',
    AfterJson  TEXT NOT NULL DEFAULT '',
    Reason    TEXT NOT NULL DEFAULT '',
    CreatedAt TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_audit_entity ON AuditLog(Entity, EntityId);
CREATE INDEX IF NOT EXISTS idx_audit_created ON AuditLog(CreatedAt);

CREATE TABLE IF NOT EXISTS Promotions (
    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
    Name        TEXT NOT NULL,
    Type        TEXT NOT NULL, -- PercentOff, AmountOff, Bogo, MixMatch
    TargetType  TEXT NOT NULL DEFAULT 'Product', -- Product, Category, Cart
    TargetId    INTEGER NOT NULL DEFAULT 0,
    Value       REAL NOT NULL DEFAULT 0,
    MinQty      INTEGER NOT NULL DEFAULT 1,
    MinAmount   REAL NOT NULL DEFAULT 0,
    CouponCode  TEXT NOT NULL DEFAULT '',
    Priority    INTEGER NOT NULL DEFAULT 0,
    StartAt     TEXT,
    EndAt       TEXT,
    IsActive    INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS PaymentTransactions (
    Id             INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId         INTEGER NOT NULL DEFAULT 0,
    PaymentId      INTEGER NOT NULL DEFAULT 0,
    Provider       TEXT NOT NULL DEFAULT 'Internal',
    Type           TEXT NOT NULL, -- Sale, Refund, Void
    Status         TEXT NOT NULL, -- Pending, Authorized, Captured, Failed, Refunded, Voided
    Amount         REAL NOT NULL DEFAULT 0,
    Currency       TEXT NOT NULL DEFAULT 'KES',
    IdempotencyKey TEXT NOT NULL DEFAULT '',
    ExternalRef    TEXT NOT NULL DEFAULT '',
    AuthCode       TEXT NOT NULL DEFAULT '',
    Last4          TEXT NOT NULL DEFAULT '',
    CreatedAt      TEXT NOT NULL,
    UpdatedAt      TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_payment_tx_sale ON PaymentTransactions(SaleId);
CREATE INDEX IF NOT EXISTS idx_payment_tx_status ON PaymentTransactions(Status);

CREATE TABLE IF NOT EXISTS Refunds (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    SaleId       INTEGER NOT NULL REFERENCES Sales(Id),
    RefundNo     TEXT NOT NULL UNIQUE,
    Total        REAL NOT NULL DEFAULT 0,
    Reason       TEXT NOT NULL DEFAULT '',
    Cashier      TEXT NOT NULL,
    RefundMethod TEXT NOT NULL DEFAULT 'Original',
    CreatedAt    TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS RefundItems (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    RefundId  INTEGER NOT NULL REFERENCES Refunds(Id) ON DELETE CASCADE,
    SaleItemId INTEGER NOT NULL DEFAULT 0,
    ProductId INTEGER NOT NULL REFERENCES Products(Id),
    Quantity  INTEGER NOT NULL CHECK (Quantity > 0),
    Amount    REAL NOT NULL DEFAULT 0,
    Restock   INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS StoreCredits (
    Id         INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerId INTEGER NOT NULL DEFAULT 0,
    Code       TEXT NOT NULL UNIQUE,
    Amount     REAL NOT NULL DEFAULT 0,
    Balance    REAL NOT NULL DEFAULT 0,
    Reason     TEXT NOT NULL DEFAULT '',
    CreatedAt  TEXT NOT NULL,
    UpdatedAt  TEXT NOT NULL,
    IsActive   INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS SyncOutbox (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Entity    TEXT NOT NULL,
    EntityId  TEXT NOT NULL,
    EventType TEXT NOT NULL,
    Payload   TEXT NOT NULL,
    Status    TEXT NOT NULL DEFAULT 'Pending', -- Pending, Sent, Failed
    Attempts  INTEGER NOT NULL DEFAULT 0,
    CreatedAt TEXT NOT NULL,
    SentAt    TEXT
);

CREATE INDEX IF NOT EXISTS idx_sync_status ON SyncOutbox(Status, CreatedAt);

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

