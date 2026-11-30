# NexaMart POS

A Windows Forms retail point-of-sale and inventory application built in C# / .NET 10. It replaces paper sales books with atomic, auditable transactions: every sale writes its header, line items, stock changes and stock-movement log in one SQLite transaction.

## Problem it solves

A small shop needs to (1) calculate sales and VAT correctly, (2) know when stock is running low, and (3) keep a reliable record of daily transactions. NexaMart POS provides a single desktop workspace for sales, products, customers, receipts and reports.

## Features

- **MDI workspace** with 7 child forms: Dashboard, Products & Inventory, Point of Sale, Customers, Sales History, Report Center and Receive Stock.
- **Atomic sales processing** — `Sales`, `SaleItems`, `StockMovements` and guarded stock updates commit together or roll back together.
- **Stock control** — low-stock highlighting, reorder levels, and supplier receipt transactions.
- **Usability** — MenuStrip, ToolStrip, ContextMenuStrip, keyboard shortcuts, status bar, consistent navy/teal theme, generated ImageList icons, validation and clear feedback.
- **Relational SQLite database** — 6 tables with foreign keys, CHECK constraints and indexes; created and seeded automatically on first run.
- **Reports** — sales by payment method, daily sales, top customers, top sellers, low stock and stock value by category.

## Screenshots

Captured from the running application (`NexaMartPOS.exe --capture=Screenshots`).

| Dashboard | Products & Inventory |
| --- | --- |
| ![Dashboard](Screenshots/01_dashboard.png) | ![Products](Screenshots/02_products.png) |

| Point of Sale (cart + VAT + payment) | Customers |
| --- | --- |
| ![Point of Sale](Screenshots/03_pos.png) | ![Customers](Screenshots/04_customers.png) |

| Sales History | Report Center |
| --- | --- |
| ![Sales History](Screenshots/05_transactions.png) | ![Reports](Screenshots/06_reports.png) |

| Receive Stock / movement audit | |
| --- | --- |
| ![Receive Stock](Screenshots/07_restock.png) | |

## UML diagrams

### Use-case map

```mermaid
flowchart LR
    Cashier((Cashier)) --> UC1[Create sale transaction]
    Cashier --> UC2[Select products and set quantities]
    Cashier --> UC3[Apply discount and choose payment method]
    Cashier --> UC4[Print/view receipt]
    Cashier --> UC5[Inspect sales history]
    Manager((Shop manager)) --> UC6[Manage products and categories]
    Manager --> UC7[Receive supplier stock]
    Manager --> UC8[Maintain customers]
    Manager --> UC9[Run sales and inventory reports]
    UC1 --> UC2
    UC1 --> UC3
    UC1 --> UC4
    UC6 --> UC7
```

### MDI structure

```mermaid
flowchart TB
    Main[MainForm - MDI container, menu, toolbar, status bar] --> Dash[DashboardForm]
    Main --> Products[ProductsForm]
    Main --> POS[POSForm]
    Main --> Customers[CustomersForm]
    Main --> History[TransactionsForm]
    Main --> Reports[ReportsForm]
    Main --> Restock[RestockForm]
    Main --> Help[HelpForm - modal dialog]
```

### Core classes

```mermaid
classDiagram
    class Product {
        +int Id
        +string Name
        +string Sku
        +int CategoryId
        +decimal Price
        +decimal Cost
        +int StockLevel
        +int ReorderLevel
        +bool IsLowStock
    }
    class CartLine {
        +int ProductId
        +string ProductName
        +decimal UnitPrice
        +int Quantity
        +decimal LineTotal
    }
    class Sale {
        +long Id
        +string InvoiceNo
        +int CustomerId
        +DateTime SaleDate
        +decimal SubTotal
        +decimal Tax
        +decimal Discount
        +decimal Total
        +string PaymentMethod
    }
    class Customer {
        +int Id
        +string Name
        +string Phone
        +string Email
        +decimal TotalSpend
    }
    class Database {
        +Initialize()
        +Open()
        +Query(sql)
        +Scalar(sql)
        +Execute(sql)
        +NextInvoice(connection, transaction)
    }
    class MainForm {
        +OpenChild~T~()
        +OpenChild(Form)
    }
    Database ..> Product : reads/writes
    Database ..> Sale : reads/writes
    Database ..> Customer : reads/writes
    Product "1" --> "0..*" CartLine : added to cart
    CartLine "0..*" --> "1" Sale : becomes line item
    Customer "1" --> "0..*" Sale : places
    MainForm o-- POSForm : hosts
    MainForm o-- ProductsForm : hosts
```

### Sale transaction sequence

```mermaid
sequenceDiagram
    actor Cashier
    participant POS as POSForm
    participant DB as SQLite
    Cashier->>POS: Add products / edit quantity
    POS->>DB: SELECT products
    DB-->>POS: Product list with live stock
    Cashier->>POS: Complete Sale
    POS->>DB: BEGIN TRANSACTION
    POS->>DB: NextInvoice + INSERT Sales
    loop each cart line
        POS->>DB: UPDATE Products WHERE StockLevel >= qty
        POS->>DB: INSERT SaleItems
        POS->>DB: INSERT StockMovements
    end
    alt all writes succeed
        POS->>DB: COMMIT
        POS-->>Cashier: Invoice number and receipt
    else failure or insufficient stock
        POS->>DB: ROLLBACK
        POS-->>Cashier: Error message, no partial data
    end
```

### Entity-relationship model

```mermaid
erDiagram
    CATEGORIES ||--o{ PRODUCTS : contains
    CUSTOMERS  ||--o{ SALES : places
    SALES      ||--o{ SALE_ITEMS : includes
    PRODUCTS   ||--o{ SALE_ITEMS : appears_in
    PRODUCTS   ||--o{ STOCK_MOVEMENTS : tracked_by

    PRODUCTS {
        int Id PK
        string Name
        string Sku UK
        int CategoryId FK
        real Price
        real Cost
        int StockLevel
        int ReorderLevel
    }
    SALES {
        int Id PK
        string InvoiceNo UK
        int CustomerId FK
        text SaleDate
        real SubTotal
        real Tax
        real Discount
        real Total
        string PaymentMethod
    }
    SALE_ITEMS {
        int Id PK
        int SaleId FK
        int ProductId FK
        string ProductName
        real UnitPrice
        int Quantity
        real LineTotal
    }
    STOCK_MOVEMENTS {
        int Id PK
        int ProductId FK
        int Change
        string Reason
        string Reference
        text CreatedAt
    }
```

## Build and run

Requirements: **Windows x64** and .NET 10 SDK for building (the published release exe needs no runtime installation).

```powershell
cd NexaMartPOS
dotnet build
dotnet run
```

The database is created and seeded on first run at `bin/Debug/net10.0-windows/Data/nexamart.db`.

To regenerate the screenshots:

```powershell
.\bin\Debug\net10.0-windows\NexaMartPOS.exe --capture=Screenshots
```

## Distribution

Download `NexaMartPOS_v1.0_win-x64.zip` from the [Releases](../../releases) page, extract it and run `NexaMartPOS.exe`. It is a self-contained single-file build (`publish/win-x64/NexaMartPOS.exe`) — no .NET install or separate SQLite DLLs are required. On first launch it creates its own `Data/nexamart.db` next to the exe.

## Project layout

```text
NexaMartPOS/
  Program.cs            Application entry point, startup DB initialisation
  MainForm.cs           MDI container, MenuStrip, ToolStrip, StatusStrip, capture mode
  DashboardForm.cs      KPI cards, GDI+ chart, recent transactions
  ProductsForm.cs       TreeView + ListView inventory browser
  POSForm.cs            Cart, VAT/discount, atomic CompleteSale
  CustomersForm.cs      Customer grid and purchase history
  TransactionsForm.cs   Date-filtered sales history and line items
  ReportsForm.cs        TreeView-driven SQL reports
  RestockForm.cs        Supplier receipts and movement audit
  Dialogs.cs            Edit dialogs, receipt and help (scrollable text)
  Database.cs           SQLite connection helpers, schema loader, seed data
  Models.cs             Domain models
  Theme.cs              Colours, fonts, generated icons, shared control styling
  schema.sql            Relational schema, constraints and indexes
  Screenshots/          Seven captured application windows
  build_report.py       Regenerates the assignment PDF from source + DB
```

## Documentation

- Full assignment report (design decisions, code listings, screenshots): `docs/NexaMartPOS_Assignment_Report.pdf`
- Contributing: [CONTRIBUTING.md](CONTRIBUTING.md)
- Security policy: [SECURITY.md](SECURITY.md)
- License: [MIT](LICENSE)

## Tests / verification

`dotnet build` completes with 0 warnings and 0 errors. First-run seed data: 8 categories, 19 products, 5 customers, 9 sales, 27 sale items and 27 stock movements. A manual end-to-end test is described in section 6 of the PDF report.

## License

Released under the MIT License. See [LICENSE](LICENSE).
