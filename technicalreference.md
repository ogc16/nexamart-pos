# NexaMartPOS — Windows Forms Technical Reference

> **Brief:** Design and develop a Windows Forms application that solves a real-life transaction-processing problem, uses an MDI parent with at least three child forms, uses standard Windows Forms controls such as ListView, ImageList, TreeView, menus, toolbars and scroll bars, connects to a relational database for saving and retrieving data, and has good look and feel/usability.
>
> This document is a reference write-up for the **NexaMartPOS** application. It explains the design, implementation, database structure, transaction flow and verification. Code snippets are included so that the answer can be used as a model implementation.

---

## 1. Title

**Design and Development of a Relational-Database Windows Forms Point-of-Sale and Inventory Management System — NexaMartPOS**

---

## 2. Problem statement

Small retail shops often record sales manually using paper books or spreadsheets. This causes several problems:

- Incorrect calculation of VAT, discounts and change.
- Difficulty tracking daily cash and total sales.
- Stock levels that are not updated immediately after a sale.
- No reliable audit trail for stock receipts, adjustments and sales.
- Slow customer service during peak hours.
- Difficulty searching past transactions and printing receipts.

**NexaMartPOS** solves these problems by providing a desktop Windows Forms application where a cashier or manager can:

1. Register products and categories.
2. Add customers.
3. Process sales using a point-of-sale screen.
4. Accept cash, mobile money, card and other payment methods.
5. Print or save a QR-verified receipt.
6. Receive stock from suppliers and record stock adjustments.
7. View dashboard figures, sales history and reports.
8. Store all records in a relational SQLite database.

---

## 3. Requirements coverage

| Requirement | How the application satisfies it | Main evidence in the project |
|---|---|---|
| **a) Real-life transaction processing** | The application processes retail sales: products are selected, quantities are entered, tax and discounts are calculated, payment is captured, receipt is produced, stock is deducted and all records are saved atomically. | `POSForm.cs`, `PosSaleService.cs`, `PaymentForm.cs`, `ReceiptForm` in `Dialogs.cs` |
| **b) MDI and at least 3 child forms** | `MainForm` is a true WinForms MDI parent (`IsMdiContainer = true`) whose `MdiClient` stays a direct child, docked `Fill` in the central workspace between the docked sidebar, app bar and status bar. Child forms are created with `MdiParent = this` and maximized inside it: `DashboardForm`, `POSForm`, `ProductsForm`, `CustomersForm`, `TransactionsForm`, `ReportsForm`, `RestockForm`, and others. | `MainForm.cs`, all `*Form.cs` child forms |
| **c) ListView, ImageList, TreeView, Menus, Tool Bar, Scroll bars** | `ListView` is used for products and recent transactions; `ImageList` supplies icons; `TreeView` is used in the Report Center; menu and toolbar provide navigation; scroll bars are provided by `AutoScroll`, `ListView`, `TreeView`, `DataGridView` and multiline controls. | `Theme.cs`, `POSForm.cs`, `DashboardForm.cs`, `ReportsForm.cs`, `ProductsForm.cs`, `Dialogs.cs` |
| **d) Relational database save/retrieve** | SQLite database with related tables: `Categories`, `Products`, `Customers`, `Sales`, `SaleItems`, `StockMovements`, `Payments`, `Users`, `AuditLog`, etc. Data is saved and retrieved using parameterized SQL. | `schema.sql`, `Database.cs`, `PosSaleService.cs`, `RestockForm.cs` |
| **e) Good look and feel/usability** | Consistent theme, colour-coded status, cards, clear labels, keyboard shortcuts, validation messages, docking layouts, search boxes, responsive panels, readable fonts and clear feedback. | `Theme.cs`, `MainForm.cs`, all child forms |

---

## 4. Functional modules

### 4.1 Main modules

| Module | Purpose |
|---|---|
| Login | Authenticates the user before the workspace opens. |
| Dashboard | Shows sales today, cash today, transactions, low stock and recent sales. |
| Point of Sale | Allows scanning/selecting products, changing quantities, applying discounts, calculating tax and completing payment. |
| Products | Maintains the product catalogue, categories, prices, cost, stock levels and product icons. |
| Customers | Maintains customer records and displays purchase history. |
| Sales History | Searches past invoices and displays sale lines/receipts. |
| Report Center | Displays sales, inventory and customer reports using a TreeView navigator. |
| Receive Stock | Records supplier receipts and stock adjustments with an audit trail. |
| Settings | Configures shop name, currency, tax rate, locale and receipt settings. |

### 4.2 Main workflow

```mermaid
flowchart LR
    A[Login] --> B[Main MDI Workspace]
    B --> C[Dashboard]
    B --> D[Products]
    B --> E[Point of Sale]
    B --> F[Customers]
    B --> G[Sales History]
    B --> H[Reports]
    B --> I[Receive Stock]

    D --> J[Add category and product]
    J --> E
    E --> K[Payment]
    K --> L[Save Sale + SaleItems + Payments]
    L --> M[Update Stock + StockMovements]
    M --> N[Receipt / QR]
    L --> C
    L --> G
```

---

## 5. Application architecture

The application follows a simple layered Windows Forms architecture:

```text
Presentation layer
    MainForm and child forms: DashboardForm, POSForm, ProductsForm, etc.

Business/service layer
    PosSaleService, PromotionService, TaxService, AuditService,
    ShiftService, RefundService, StoreCreditService, QrService.

Data access layer
    Database.cs provides Initialize(), Open(), Query(), Scalar() and Execute().

Database
    SQLite file: Data/nexamart.db
```

### Advantages of this design

- Forms remain responsible for input and display.
- Transaction rules are centralised in service classes.
- SQL is parameterised, reducing SQL injection risk.
- The database file is local, portable and relational.
- Sales, stock movements and audit records can be committed together.

---

## 6. MDI parent and child forms

### 6.1 MDI structure

For strict compliance with the brief, `MainForm` is the MDI container. It provides the menu, toolbar and status bar, while the child forms perform individual tasks.

```mermaid
flowchart TB
    Main[MainForm - MDI Parent] --> Dash[DashboardForm]
    Main --> POS[POSForm]
    Main --> Prod[ProductsForm]
    Main --> Cust[CustomersForm]
    Main --> Hist[TransactionsForm]
    Main --> Rep[ReportsForm]
    Main --> Stock[RestockForm]
    Main --> Help[HelpForm - modal dialog]
```

### 6.2 Reference MDI parent implementation

```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NexaMartPOS;

public sealed class MainForm : Form
{
    private readonly MenuStrip _menu = new MenuStrip();
    private readonly ToolStrip _toolbar = new ToolStrip();
    private readonly StatusStrip _status = new StatusStrip();
    private readonly ToolStripStatusLabel _statusText =
        new ToolStripStatusLabel("Ready");

    private readonly Dictionary<Type, Form> _children = new Dictionary<Type, Form>();

    public MainForm()
    {
        Text = "NexaMart POS";
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1024, 680);
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9F);

        BuildMenu();
        BuildToolbar();
        BuildStatusBar();

        Controls.Add(_menu);
        Controls.Add(_toolbar);
        Controls.Add(_status);
        MainMenuStrip = _menu;

        OpenChild<DashboardForm>();
    }

    private void BuildMenu()
    {
        AddMenuItem("File", "&File");
        AddMenuItem("New Sale", "New &Sale", (s, e) => OpenChild<POSForm>());
        AddMenuItem("Products", "&Products", (s, e) => OpenChild<ProductsForm>());
        AddMenuItem("Exit", "E&xit", (s, e) => Close(), "file");

        AddMenuItem("Stock", "&Stock");
        AddMenuItem("Receive Stock", "&Receive Stock",
            (s, e) => OpenChild<RestockForm>(), "stock");

        AddMenuItem("Customers", "&Customers");
        AddMenuItem("Customer List", "&Customer List",
            (s, e) => OpenChild<CustomersForm>(), "customers");

        AddMenuItem("Reports", "&Reports");
        AddMenuItem("Sales History", "&Sales History",
            (s, e) => OpenChild<TransactionsForm>(), "history");
        AddMenuItem("Report Center", "&Report Center",
            (s, e) => OpenChild<ReportsForm>(), "reports");

        AddMenuItem("Help", "&Help");
        AddMenuItem("User Guide", "&User Guide",
            (s, e) => new HelpForm().ShowDialog(this));
    }

    private void AddMenuItem(string key, string text,
        EventHandler onClick = null, string parentKey = null)
    {
        ToolStripMenuItem item = new ToolStripMenuItem(text);
        if (onClick != null) item.Click += onClick;

        if (parentKey == null)
        {
            _menu.Items.Add(key, item);
            return;
        }

        if (_menu.Items[parentKey] is ToolStripMenuItem parent)
            parent.DropDownItems.Add(item);
    }

    private void BuildToolbar()
    {
        _toolbar.Text = "Main Toolbar";

        AddToolButton("New Sale", (s, e) => OpenChild<POSForm>());
        AddToolButton("Products", (s, e) => OpenChild<ProductsForm>());
        AddToolButton("Customers", (s, e) => OpenChild<CustomersForm>());
        AddToolButton("Receive Stock", (s, e) => OpenChild<RestockForm>());
        AddToolButton("Reports", (s, e) => OpenChild<ReportsForm>());
        AddToolButton("Exit", (s, e) => Close());
    }

    private void AddToolButton(string text, EventHandler onClick)
    {
        ToolStripButton button = new ToolStripButton(text);
        button.Click += onClick;
        _toolbar.Items.Add(button);
    }

    private void BuildStatusBar()
    {
        _status.Items.Add(_statusText);
        _status.Items.Add(new ToolStripStatusLabel(DateTime.Now.ToString("dd MMM yyyy")));
    }

    public Form OpenChild<T>() where T : Form, new()
    {
        Type type = typeof(T);

        // Use the same cache for lookup and storage. Fall back to MdiChildren
        // only if a form was closed outside this method.
        if (_children.TryGetValue(type, out Form cached) && !cached.IsDisposed)
        {
            cached.Activate();
            _statusText.Text = "Opened: " + cached.Text;
            return cached;
        }

        foreach (Form child in MdiChildren)
        {
            if (child.GetType() == type)
            {
                _children[type] = child;
                child.Activate();
                _statusText.Text = "Opened: " + child.Text;
                return child;
            }
        }

        Form form = new T();
        form.MdiParent = this;
        form.WindowState = FormWindowState.Maximized;
        form.FormClosed += (s, e) => _children.Remove(type);
        _children[type] = form;
        form.Show();

        _statusText.Text = "Opened: " + form.Text;
        return form;
    }
}
```

Each child form is a normal Windows Form, for example:

```csharp
public sealed class POSForm : Form
{
    public POSForm()
    {
        Text = "Point of Sale";
        BackColor = Color.White;
        BuildInterface();
    }

    // ListView, search box, cart grid, payment button, etc.
}
```

> **Implementation note:** the live `MainForm.cs` uses true WinForms MDI (`IsMdiContainer = true`). The framework-created `MdiClient` remains a direct child of the parent, docked `Fill`, while a real `MenuStrip` (`Top`), `ToolStrip` (`Top`), styled app bar (`Top`), custom sidebar (`Left`) and real `StatusStrip` (`Bottom`) are docked around it. This leaves the `MdiClient` in the central workspace area. Every child form is assigned `MdiParent = this` and shown maximized. Reparenting the `MdiClient` is deliberately avoided: doing so makes `IsMdiContainer` false and causes `ArgumentException` on `MdiParent` project.

---

## 7. Windows Forms controls used

### 7.1 ListView and ImageList

The point-of-sale product picker and dashboard recent-sales list use `ListView` controls. Icons are generated and stored in an `ImageList`.

```csharp
public static ImageList CreateImageList(bool large = false)
{
    int size = large ? 32 : 18;
    ImageList images = new ImageList
    {
        ImageSize = new Size(size, size),
        ColorDepth = ColorDepth.Depth32Bit
    };

    foreach (string key in Icons.Keys)
        images.Images.Add(key, Icon(key, size));

    return images;
}

public static ListView CreateListView(bool largeIcons = false)
{
    return new ListView
    {
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false,
        GridLines = false,
        SmallImageList = CreateImageList(false),
        LargeImageList = CreateImageList(true),
        BorderStyle = BorderStyle.None,
        Font = BodyFont,
        BackColor = Paper,
        ForeColor = Ink
    };
}
```

Adding a product to the POS ListView:

```csharp
ListViewItem item = new ListViewItem(product.Name, product.ImageKey)
{
    Tag = product
};
item.SubItems.Add(Theme.Money(product.Price));
item.SubItems.Add(product.StockLevel.ToString());
_products.Items.Add(item);
```

### 7.2 TreeView

The Report Center uses a `TreeView` to navigate reports.

```csharp
public static TreeView CreateTree()
{
    return new TreeView
    {
        ImageList = CreateImageList(false),
        Font = BodyFont,
        HideSelection = false,
        BackColor = Paper,
        BorderStyle = BorderStyle.None,
        ItemHeight = 28,
        Indent = 18
    };
}
```

Example nodes:

```csharp
_tree.Nodes.Add("sales", "Sales Reports");
_tree.Nodes["sales"].Nodes.Add("daily", "Daily Sales");
_tree.Nodes["sales"].Nodes.Add("payments", "Sales by Payment Method");
_tree.Nodes.Add("stock", "Inventory Reports");
_tree.Nodes["stock"].Nodes.Add("low", "Low Stock");
_tree.Nodes["stock"].Nodes.Add("value", "Stock Value by Category");
```

### 7.3 Menus and toolbar

`MenuStrip` and `ToolStrip` provide navigation. They allow the user to open child forms without memorising shortcuts. Common actions also have keyboard shortcuts such as `F2` to complete a sale.

### 7.4 Scroll bars

Scrolling is provided by:

- `Panel.AutoScroll = true` in long product/customer forms.
- `ListView` scrolling when many products or sales are displayed.
- `TreeView` scrolling when many reports are listed.
- `DataGridView` scrolling for sale lines, movements and reports.
- `TextBox.Multiline = true` with `ScrollBars = ScrollBars.Vertical` for notes.

Example:

```csharp
Panel content = new Panel
{
    Dock = DockStyle.Fill,
    AutoScroll = true,
    Padding = new Padding(24, 20, 24, 70)
};
```

---

## 8. Relational database design

### 8.1 Database connection

The application uses SQLite through `Microsoft.Data.Sqlite`. The database file is created automatically on first launch.

```csharp
private static readonly string DataDirectory =
    Path.Combine(AppContext.BaseDirectory, "Data");

public static string DatabasePath { get; } =
    Path.Combine(DataDirectory, "nexamart.db");

public static string ConnectionString =>
    $"Data Source={DatabasePath};Foreign Keys=True;Pooling=True;";

public static SqliteConnection Open()
{
    SqliteConnection connection = new SqliteConnection(ConnectionString);
    connection.Open();
    return connection;
}
```

`Database.Initialize()` reads the embedded `schema.sql`, executes it and applies migrations.

### 8.2 Core tables

```sql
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
```

The same columns are present in `schema.sql`, and the `ALTER TABLE` statements in `Database.ApplyMigrations()` remain idempotent for older databases. This keeps a fresh install and an upgraded install aligned with the verification query in Section 12.

### 8.3 Relationships

```mermaid
erDiagram
    CATEGORIES ||--o{ PRODUCTS : contains
    CUSTOMERS  ||--o{ SALES      : places
    SALES      ||--o{ SALEITEMS  : has
    PRODUCTS   ||--o{ SALEITEMS  : appears_in
    PRODUCTS   ||--o{ STOCKMOVEMENTS : records
```

### 8.4 Safe numeric conversion from SQLite

SQLite may return whole-number values as `Int64`. `DataRowExtensions.Field<double>()` performs a direct cast and can throw `InvalidCastException`. Therefore the application uses `Convert.ToDecimal` / `Convert.ToDouble` helpers.

```csharp
private static double ToDouble(DataRow row, string column)
{
    return row.IsNull(column)
        ? 0d
        : Convert.ToDouble(row[column], System.Globalization.CultureInfo.InvariantCulture);
}

private static decimal ToDecimal(DataRow row, string column)
{
    return row.IsNull(column)
        ? 0m
        : Convert.ToDecimal(row[column], System.Globalization.CultureInfo.InvariantCulture);
}
```

Example use in customer retrieval:

```csharp
return table.AsEnumerable().Select(row => new Customer
{
    Id = Convert.ToInt32(row["Id"]),
    Name = Convert.ToString(row["Name"]) ?? string.Empty,
    Phone = Convert.ToString(row["Phone"]) ?? string.Empty,
    Email = Convert.ToString(row["Email"]) ?? string.Empty,
    CreatedAt = Convert.ToString(row["CreatedAt"]) ?? string.Empty,
    TotalSpend = row.IsNull("TotalSpend")
        ? 0m
        : Convert.ToDecimal(row["TotalSpend"])
}).ToList();
```

This prevents startup crashes when forms such as `POSForm`, `DashboardForm` or `CustomersForm` load customers.

---

## 9. Transaction processing

### 9.1 Sale transaction

A completed sale must update several related tables. To avoid partial records, the application writes them inside one SQLite transaction.

Operations performed:

1. Generate the next invoice number.
2. Insert the sale header into `Sales`.
3. For each cart line:
   - check/deduct stock;
   - insert a row into `SaleItems`;
   - insert a negative movement into `StockMovements`.
4. Insert payment records.
5. Update loyalty points where applicable.
6. Write the audit log entry using the same connection and transaction.
7. Commit the transaction.
8. If any step fails, roll back everything.

Reference code:

```csharp
using SqliteConnection connection = Database.Open();

// BEGIN IMMEDIATE: reserve the write lock before generating the invoice number.
using SqliteTransaction transaction = connection.BeginTransaction(deferred: false);

try
{
    string invoice = Database.NextInvoice(connection, transaction);

    // 1. Insert sale header.
    using (SqliteCommand sale = connection.CreateCommand())
    {
        sale.Transaction = transaction;
        sale.CommandText = @"
            INSERT INTO Sales(InvoiceNo, CustomerId, SaleDate, SubTotal,
                              Tax, Discount, Total, PaymentMethod, Cashier)
            VALUES(@invoice, @customer, @date, @subtotal,
                   @tax, @discount, @total, @payment, @cashier);
            SELECT last_insert_rowid();";

        sale.Parameters.AddWithValue("@invoice", invoice);
        sale.Parameters.AddWithValue("@customer", customerId);
        sale.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sale.Parameters.AddWithValue("@subtotal", totals.SubTotal);
        sale.Parameters.AddWithValue("@tax", totals.Tax);
        sale.Parameters.AddWithValue("@discount", totals.Discount);
        sale.Parameters.AddWithValue("@total", totals.Total);
        sale.Parameters.AddWithValue("@payment", paymentSummary);
        sale.Parameters.AddWithValue("@cashier", cashier);

        saleId = Convert.ToInt64(sale.ExecuteScalar());
    }

    // 2. Insert lines and stock movements.
    foreach (CartLine line in cart)
    {
        using SqliteCommand item = connection.CreateCommand();
        item.Transaction = transaction;
        item.CommandText = @"
            INSERT INTO SaleItems(SaleId, ProductId, ProductName,
                                  UnitPrice, Quantity, LineTotal)
            VALUES(@sale, @product, @name, @price, @qty, @total);";

        item.Parameters.AddWithValue("@sale", saleId);
        item.Parameters.AddWithValue("@product", line.ProductId);
        item.Parameters.AddWithValue("@name", line.ProductName);
        item.Parameters.AddWithValue("@price", line.UnitPrice);
        item.Parameters.AddWithValue("@qty", line.Quantity);
        item.Parameters.AddWithValue("@total", line.LineTotal);
        item.ExecuteNonQuery();

        using SqliteCommand movement = connection.CreateCommand();
        movement.Transaction = transaction;
        movement.CommandText = @"
            INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt)
            VALUES(@product, @change, 'Sale', @reference, @date);";

        movement.Parameters.AddWithValue("@product", line.ProductId);
        movement.Parameters.AddWithValue("@change", -line.Quantity);
        movement.Parameters.AddWithValue("@reference", invoice);
        movement.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        movement.ExecuteNonQuery();

        // Stock is deducted with a guarded UPDATE.
        using SqliteCommand stock = connection.CreateCommand();
        stock.Transaction = transaction;
        stock.CommandText = @"
            UPDATE Products
               SET StockLevel = StockLevel - @qty
             WHERE Id = @id AND StockLevel >= @qty;";
        stock.Parameters.AddWithValue("@qty", line.Quantity);
        stock.Parameters.AddWithValue("@id", line.ProductId);

        if (stock.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("Insufficient stock.");
    }

    // Audit is inside the transaction: a logging failure rolls back the sale.
    AuditService.Log(connection, transaction, "Sale", saleId.ToString(), "Complete", cashier,
        afterJson: $"{{\"invoice\":\"{invoice}\",\"total\":{totals.Total}}}");

    transaction.Commit();
}
catch
{
    try { transaction.Rollback(); } catch { }
    throw;
}
```

Invoice numbers are generated inside the same transaction. This is the helper referenced above:

```csharp
public static string NextInvoice(SqliteConnection connection, SqliteTransaction transaction)
{
    string today = DateTime.Today.ToString("yyyyMMdd");
    string prefix = "INV-" + today + "-";
    using SqliteCommand command = connection.CreateCommand();
    command.Transaction = transaction;
    // MAX on the numeric suffix keeps numbers monotonic if earlier rows are deleted.
    command.CommandText = @"
        SELECT COALESCE(MAX(CAST(substr(InvoiceNo, length(@prefix) + 1) AS INTEGER)), 0)
        FROM Sales WHERE InvoiceNo LIKE @prefix || '%'";
    command.Parameters.AddWithValue("@prefix", prefix);
    long sequence = Convert.ToInt64(command.ExecuteScalar()) + 1;
    return $"{prefix}{sequence:D3}";
}
```

Because transactions use `BEGIN IMMEDIATE`, two checkouts cannot read the same sequence value, and the `UNIQUE` constraint on `Sales.InvoiceNo` is the final safeguard. `COUNT(*) + 1` is also safe against concurrent writers under that lock **as long as invoices are never deleted or archived**: removing an earlier row shrinks the count and reuses a number. Taking `MAX` of the numeric suffix (shown above) or keeping a dedicated sequence table avoids that reuse. The shipped `Database.NextInvoice` and `NextDisplayInvoice` use the `MAX` form.

The real application contains richer logic for promotions, tax categories, split payments, store credit, age restriction, loyalty points and admin stock overrides.

### 9.2 Receive-stock transaction

Stock receipts and adjustments are also transactional.

```csharp
using SqliteConnection connection = Database.Open();

// BEGIN IMMEDIATE locks writers before stock is read/compared.
using SqliteTransaction transaction = connection.BeginTransaction(deferred: false);

try
{
    // Read the committed level INSIDE the transaction. The UI copy may be stale.
    int before;
    using (SqliteCommand read = connection.CreateCommand())
    {
        read.Transaction = transaction;
        read.CommandText = "SELECT StockLevel FROM Products WHERE Id = @id";
        read.Parameters.AddWithValue("@id", product.Id);
        object value = read.ExecuteScalar();
        if (value == null || value == DBNull.Value)
            throw new InvalidOperationException("Product no longer exists.");
        before = Convert.ToInt32(value);
    }

    int after = before + quantity;

    using (SqliteCommand update = connection.CreateCommand())
    {
        update.Transaction = transaction;
        update.CommandText =
            "UPDATE Products SET StockLevel = @after, Cost = @cost WHERE Id = @id AND StockLevel = @before";
        update.Parameters.AddWithValue("@after", after);
        update.Parameters.AddWithValue("@cost", cost);
        update.Parameters.AddWithValue("@id", product.Id);
        update.Parameters.AddWithValue("@before", before);

        // Affected rows prove the product still exists and stock did not change.
        if (update.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("Stock changed while posting the receipt.");
    }

    using (SqliteCommand movement = connection.CreateCommand())
    {
        movement.Transaction = transaction;
        movement.CommandText = @"
            INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt)
            VALUES(@id, @change, 'Restock', @reference, @date)";
        movement.Parameters.AddWithValue("@id", product.Id);
        movement.Parameters.AddWithValue("@change", quantity);
        movement.Parameters.AddWithValue("@reference", reference);
        movement.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        movement.ExecuteNonQuery();
    }

    AuditService.Log(connection, transaction, "Stock", product.Id.ToString(),
        "Restock", AppSession.CashierName, reference,
        afterJson: $"{{\"qty\":{quantity},\"after\":{after}}}");

    transaction.Commit();
}
catch
{
    try { transaction.Rollback(); } catch { }
    throw;
}
```

`before` must come from this transaction (or a consistent snapshot), not from `product.StockLevel` held by the form: that object was loaded earlier and can be stale. The guarded `UPDATE ... WHERE StockLevel = @before` is what makes the read safe — it affects zero rows if the value changed, and the code throws and rolls back instead of overwriting another writer's change. Because the transaction is opened with `BEGIN IMMEDIATE` before the read, no other writer can interleave between the `SELECT` and the `UPDATE`. The adjustment path applies the same pattern and re-checks `@after >= 0` inside the transaction.

The redesigned Receive Stock screen shows:

- **Received today** and **Sold today** summary cards.
- A product hint showing current stock, SKU and cost.
- A **Receive Stock** card for supplier deliveries.
- An **Adjust Stock** card for damage, expiry, theft or count corrections.
- A movement grid with date, product, change, reason and reference.

---

## 10. Category creation example

The brief expects the application to save and retrieve relational data. A category is a good example because products reference categories with a foreign key.

In the product form, the **Category** combo box has a **New...** button. The user can type a category such as `Fruit` and save it before adding a product such as `Bananas`.

```csharp
private void CreateCategory()
{
    using Form prompt = new Form
    {
        Text = "New Category",
        FormBorderStyle = FormBorderStyle.FixedDialog,
        StartPosition = FormStartPosition.CenterParent,
        ClientSize = new Size(360, 150),
        MinimizeBox = false,
        MaximizeBox = false
    };

    TextBox nameBox = new TextBox { Location = new Point(16, 42), Width = 320 };
    Button save = new Button { Text = "Save", Location = new Point(16, 86), Size = new Size(100, 34) };
    Button cancel = new Button { Text = "Cancel", Location = new Point(124, 86), Size = new Size(100, 34) };

    save.Click += (s, e) =>
    {
        string name = (nameBox.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Category name is required.");
            return;
        }

        object existing = Database.Scalar(
            "SELECT Id FROM Categories WHERE lower(Name)=lower(@n) LIMIT 1",
            cmd => cmd.Parameters.AddWithValue("@n", name));

        int categoryId;

        if (existing != null && existing != DBNull.Value)
        {
            categoryId = Convert.ToInt32(existing);
        }
        else
        {
            Database.Execute(
                "INSERT INTO Categories(Name) VALUES(@n)",
                cmd => cmd.Parameters.AddWithValue("@n", name));

            categoryId = Convert.ToInt32(Database.Scalar(
                "SELECT Id FROM Categories WHERE lower(Name)=lower(@n) LIMIT 1",
                cmd => cmd.Parameters.AddWithValue("@n", name)));
        }

        LoadCategories(categoryId);
        prompt.DialogResult = DialogResult.OK;
        prompt.Close();
    };

    cancel.Click += (s, e) => { prompt.DialogResult = DialogResult.Cancel; prompt.Close(); };
    prompt.Controls.AddRange(new Control[] { nameBox, save, cancel });
    prompt.AcceptButton = save;
    prompt.CancelButton = cancel;
    prompt.ShowDialog(this);
}
```

When saving a product, the selected category is stored in `Products.CategoryId`. Department is treated as the same concept as category; for compatibility with older columns, `DepartmentId` is set to the selected category ID.

---

## 11. Look and feel and usability

The application uses a central `Theme` class to keep the interface consistent.

### 11.1 Visual design

- Soft neutral background with white content cards.
- Primary, success, warning and danger colours for actions and status.
- Consistent `Segoe UI`/Inter-style fonts.
- Rounded-feeling panels, clear margins and padding.
- Colour-coded stock and receipt states.
- Large numeric KPI values on dashboard and stock screens.
- Product icons generated from image keys such as `product`, `drink`, `snack`, `grocery`, `fresh`, etc.

### 11.2 Usability features

- Search boxes on products, customers, dashboard and sales history.
- Keyboard shortcuts: `F2` completes a sale, `F3` refocuses the scanner.
- Validation before saving products, customers and sales.
- Confirmation messages before destructive operations.
- Status bar feedback after opening forms or completing actions.
- Auto-refresh when returning to Dashboard and Sales History.
- Dialogs with `AcceptButton` and `CancelButton`.
- `AutoScroll` for long forms and `TableLayoutPanel`/docking for resizing.
- Clear empty states and helpful hints.

---

## 12. Testing and verification

The following tests demonstrate that the application meets the requirements.

| Test case | Steps | Expected result |
|---|---|---|
| Login | Launch application and sign in. | Main workspace opens. |
| MDI navigation | Open Dashboard, POS, Products and Reports from the sidebar/shortcuts. | Maximized MDI child windows open inside the `MdiClient` area of the parent. |
| Add category | Product form → Category → `New...` → type `Fruit` → Save. | Category is saved and selected. |
| Add product | Add `Bananas`, choose `Fruit`, set price and stock. | Product is saved and appears in product list/POS. |
| Process sale | Add product to cart, enter payment, complete sale. | Invoice number generated; receipt shown; stock deducted. |
| Rollback test | Enter an underpayment or force an insufficient-stock condition, then query the database. | No partial `Sales`, `SaleItems`, `Payments` or `StockMovements` rows remain. |
| SQLite numeric conversion | Add a customer with whole-number loyalty/balance values and open POS/Customers. | Forms load without `InvalidCastException`; `Int64` values convert to `decimal` safely. |
| Check database | Query `Sales` and `SaleItems`. | Sale header and lines are present. |
| Check stock trail | Query `StockMovements`. | Negative movement with sale invoice reference is present. |
| Receive stock | Restock form → choose product → enter quantity → post. | Product stock increases and positive movement is recorded. |
| Sales history | Open Sales History and filter by date. | Completed sale appears with invoice, customer, amount and status. |
| Dashboard | Open Dashboard after a sale. | Sales today, cash today and recent sales reflect the sale. |
| Reports | Report Center → choose daily sales/low stock. | Report is generated from the database. |

### Example verification queries

Run these against `bin\Debug\net10.0-windows\Data\nexamart.db` after the tests above. The literal invoice is the one printed on the receipt; substitute your own if it differs.

```sql
-- 1. Sale header and lines (relational save/retrieve, reporting queries)
SELECT s.InvoiceNo, s.SaleDate, s.Total, s.PaymentMethod, s.Status,
       si.ProductName, si.Quantity, si.UnitPrice, si.LineTotal
FROM Sales s
JOIN SaleItems si ON si.SaleId = s.Id
WHERE s.InvoiceNo = 'INV-20261221-001'
ORDER BY s.SaleDate DESC;

-- 2. Stock trail for the same sale (negative movements must match sold quantities)
SELECT ProductId, Change, Reason, Reference, CreatedAt
FROM StockMovements
WHERE Reference = 'INV-20261221-001';

-- 3. Audit trail written in the same transaction
SELECT Entity, EntityId, Action, Actor, Reason, CreatedAt
FROM AuditLog
ORDER BY Id DESC
LIMIT 10;

-- 4. Rollback check: after a failed checkout these must all be 0 for the attempted invoice
SELECT
  (SELECT COUNT(*) FROM Sales        WHERE InvoiceNo = 'INV-20261221-002') AS SalesRows,
  (SELECT COUNT(*) FROM SaleItems    WHERE SaleId = (SELECT Id FROM Sales WHERE InvoiceNo = 'INV-20261221-002')) AS ItemRows,
  (SELECT COUNT(*) FROM StockMovements WHERE Reference = 'INV-20261221-002') AS MovementRows;
```

Query 1 must return one header joined to its item rows and a total matching the receipt; query 2 must show one negative `StockMovements` row per line; query 3 must show a matching `AuditLog` row; query 4 must return three zeros after a rolled-back sale. The captured screenshots in the accompanying Word document show these exact result sets with the SQL text visible.

---

## 13. How to run the application

### Requirements

- Windows 10/11.
- .NET 10 SDK with the Windows Desktop workload. The project target is exactly `net10.0-windows` in `NexaMartPOS.csproj` (`<UseWindowsForms>true</UseWindowsForms>`). A newer SDK can compile it only if the .NET 10 Windows Desktop targeting pack is also installed.
- `Microsoft.Data.Sqlite` **10.0.11** (plus `QRCoder` 1.9.0 and `ZXing.Net` 0.16.11) restored from NuGet; an internet connection or a populated local NuGet cache is needed on first build.
- Visual Studio 2022/2025 or `dotnet` CLI.

### Confirm the runtime target on the grading machine

Before building, verify that the installed SDKs and the project file agree:

```powershell
dotnet --list-sdks        # must include a 10.0.x SDK (or 11.x with the .NET 10 targeting pack)
dotnet workload list      # windowsdesktop should be installed
Get-Content .\NexaMartPOS.csproj | Select-String 'TargetFramework|PackageReference'
```

The last command must print `net10.0-windows` and `Microsoft.Data.Sqlite ... Version="10.0.11"`. In the development environment both SDK 10.0.303 and 11.0.101 are installed and `dotnet build` completes with 0 warnings and 0 errors. If the grading machine reports that `net10.0-windows` is not supported, install the .NET 10 SDK/Windows Desktop workload rather than retargeting the project; changing the target framework would also require changing the SQLite package major version.

### Steps

```powershell
cd "C:\Users\user\OneDrive\Documents\JKUAT\3.1\Application Programming II\NexaMartPOS"
dotnet build
dotnet run
```

The database is created automatically at:

```text
bin\Debug\net10.0-windows\Data\nexamart.db
```

If a previous instance is still running, close it before building so that `NexaMartPOS.exe` is not locked.

---

## 14. Source-file map

| File | Role |
|---|---|
| `Program.cs` | Application entry point, DPI/theme setup, splash screen, login loop, capture mode and global exception handlers. |
| `NexaMartPOS.csproj` | Target framework (`net10.0-windows`), Windows Forms SDK, NuGet packages and embedded schema. |
| `MainForm.cs` | True MDI parent (`IsMdiContainer = true`), MenuStrip, ToolStrip, StatusStrip and child-form activation. |
| `SplashScreen.cs` | Startup splash shown while the database and theme initialize. |
| `LoginForm.cs` / `AuthService.cs` | Sign-in UI and credential verification against the `Users` table. |
| `AppSession.cs` | Current cashier identity, role and admin flag shared by forms and services. |
| `DashboardForm.cs` | KPI cards, recent-sales ListView, low-stock alerts and charts; refreshes on `VisibleChanged`. |
| `POSForm.cs` | Product ListView, barcode scanner input, cart quantities, discounts and checkout. |
| `PaymentForm.cs` / `PaymentGateway.cs` | Take-payment dialog, split-payment allocation, change due and payment abstraction. |
| `ProductsForm.cs` | Searchable/filterable product catalogue with ImageList icons. |
| `Dialogs.cs` | Product/customer edit dialogs, category creation, receipt dialog, QR label dialog and help dialog. |
| `CustomersForm.cs` | Customer records, search and purchase history; refreshes on `VisibleChanged`. |
| `TransactionsForm.cs` | Sales history, date/status filters, invoice lines and receipt reprint. |
| `ReportsForm.cs` | TreeView report navigator and DataGridView report output. |
| `RestockForm.cs` | Receive-stock and stock-adjustment transactions, movement grid and validation. |
| `StockCountForm.cs` | Stock-taking/count-correction screen. |
| `HeldSaleService.cs` / `HeldSalesForm.cs` | Park and resume sales (`HeldSales`, `HeldSaleItems`). |
| `RefundService.cs` / `RefundForm.cs` | Refund processing and refund UI. |
| `ShiftService.cs` / `ShiftForm.cs` | Register shifts, opening/closing and cash-drawer totals. |
| `StoreCreditService.cs` | Store-credit balance adjustments used during payment. |
| `PromotionService.cs` / `PromotionsForm.cs` | Promotion rules and their maintenance screen. |
| `TaxService.cs` | Tax-category rates and line-tax calculation. |
| `QrService.cs` | QR generation for receipts and item labels. |
| `AgreementForm.cs` | Terms/agreement display. |
| `SettingsForm.cs` | Shop name, currency, tax rate, locale and receipt settings. |
| `LocaleService.cs` | Language files and `T(key, fallback)` translations. |
| `Database.cs` | SQLite connection, schema initialization and seed rows (users, settings, register/shift), `Query`/`Scalar`/`Execute` helpers, `NextInvoice`. |
| `schema.sql` | Relational schema (foreign keys, constraints, indexes); embedded as a resource and executed on first run. |
| `PosSaleService.cs` | Atomic sale posting, totals, stock checks, guarded updates and payment allocation. |
| `AuditService.cs` | Non-transactional and transaction-bound audit writes that can roll back a sale. |
| `Theme.cs` | Colours, fonts, reusable controls, ImageList, ListView and TreeView factories. |
| `Models.cs` | Domain types such as `Product`, `Customer`, `CartLine`, `Sale` and `SaleTotals`. |

---

## 15. Conclusion

NexaMartPOS is a complete Windows Forms solution to a real retail transaction-processing problem. It provides a true MDI parent workspace with multiple child forms, uses `ListView`, `ImageList`, `TreeView`, menus, toolbars and scrollable controls, and stores all records in a relational SQLite database with foreign keys and constraints.

The most important design feature is the atomic transaction: a sale writes its header, line items, payment records, stock movements and audit entry together. The audit row is written inside the same transaction, so a logging failure rolls the sale back instead of leaving a committed sale without an audit trail. Invoice generation runs under `BEGIN IMMEDIATE` locking and derives the next number from `MAX` of the numeric suffix, so concurrent checkouts cannot collide and deleting a test invoice cannot reuse a number. Stock receipts and adjustments read the committed stock level inside the transaction, then use a guarded `UPDATE ... WHERE StockLevel = @before` with an affected-row check so a stale UI value or a concurrent change can never silently overwrite stock. Every failure path rolls back the whole unit of work.

The application was verified with the test cases, SQL queries and screenshots in Sections 12 and 13: one invoice produces matching `Sales`, `SaleItems`, negative `StockMovements` and `AuditLog` rows, while a failed checkout leaves none of them behind. It targets `net10.0-windows` with `Microsoft.Data.Sqlite` 10.0.11; the grading machine must have a compatible .NET SDK and the Windows Desktop workload, as checked with `dotnet --list-sdks`.

These design choices prevent inconsistent data and make the application suitable for a real shop environment. The consistent theme, clear navigation, validation, keyboard shortcuts and refresh behaviour also satisfy the requirement for good look and feel and usability.

**End of reference answer.**
