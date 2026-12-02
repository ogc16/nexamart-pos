# NexaMart POS

A Windows Forms retail point-of-sale and inventory application built in C# / .NET 10. It replaces paper sales books with atomic, auditable transactions: every sale writes its header, line items, stock changes and stock-movement log in one SQLite transaction.

## Problem it solves

A small shop needs to (1) calculate sales and VAT correctly, (2) know when stock is running low, and (3) keep a reliable record of daily transactions. NexaMart POS provides a single desktop workspace for sales, products, customers, receipts and reports.

## Features

- **MDI workspace** with 7 child forms: Dashboard, Products & Inventory, Point of Sale, Customers, Sales History, Report Center and Receive Stock.
- **Atomic sales processing** — `Sales`, `SaleItems`, `Payments`, `StockMovements` and guarded stock updates commit together or roll back together.
- **Split payments** — one sale can combine several payment methods (cash + mobile money + card, etc.). The touch-friendly payment step adds multiple tender lines and computes the balance and change due.
- **Change due** — overpayments against cash are calculated and displayed in a large touch-friendly typeface.
- **Stock control** — low-stock highlighting, reorder levels, and supplier receipt transactions; selling beyond available stock is blocked unless an Admin cashier overrides (audited in `StockOverrides`).
- **Held sales** — cashiers park a ticket to the database (`HeldSales`, `HeldSaleItems`), serve the next customer and resume or delete it later.
- **Supermarket-style checkout** — scan-first search box, category chips, one-tap favourite tiles, +/- quantity steppers, live cart count, and a large green `COMPLETE SALE` button (F2, with F3 to refocus the scanner).
- **Usability** — MenuStrip, ToolStrip, ContextMenuStrip, keyboard shortcuts, status bar, consistent theme, generated ImageList icons, validation and clear feedback.
- **Locale service** — single source of truth for shop name, tax ID, currency, VAT rate and date/currency formatting used by the checkout, reports and thermal receipt.
- **Relational SQLite database** — 12 tables with foreign keys, CHECK constraints and indexes; created and seeded automatically on first run (existing databases migrate in place).
- **Reports** — sales by payment method, daily sales, top customers, top sellers, low stock and stock value by category.
- **QR item scanning** — keyboard-wedge scanners, SKU entry, or decoding a QR from an image; all paths add the matching product to the cart.
- **QR item labels** — generate and save a printable QR label for any product (`NEXAMART:ITEM:<SKU>`).
- **QR receipts** — every receipt carries a signed QR (`invoice | date | total | SHA-256 fingerprint`); receipts can be saved as PNG or printed.
- **58mm thermal receipt** — printed through `PrintDocument` on 58mm thermal paper with shop name, tax ID, invoice, date/time, cashier, items, totals, payment breakdown, change due and thank-you footer.
- **Adaptive layouts** — main views use docking/table-layout panels that fill the window; dialogs (receipt, payment, help, held sales) are resizable with minimum sizes so they fit smaller laptops and large desktop monitors.
- **Loyalty cards** — customers may hold a loyalty card; every completed sale awards points (configurable per currency unit via the `LoyaltyPointValue` setting) inside the same atomic transaction.

## Screenshots

Captured from the running application (`NexaMartPOS.exe --capture=Screenshots`).

| Dashboard | Products & Inventory |
| --- | --- |
| ![Dashboard](Screenshots/01_dashboard.png) | ![Products](Screenshots/02_products.png) |

| Point of Sale (scan, quick tiles, cart, VAT, pay) | Customers |
| --- | --- |
| ![Point of Sale](Screenshots/03_pos.png) | ![Customers](Screenshots/04_customers.png) |

| Sales History | Report Center |
| --- | --- |
| ![Sales History](Screenshots/05_transactions.png) | ![Reports](Screenshots/06_reports.png) |

| Receive Stock / movement audit | Item QR label |
| --- | --- |
| ![Receive Stock](Screenshots/07_restock.png) | ![Item QR](Screenshots/08_itemqr.png) |

| QR-verified receipt | |
| --- | --- |
| ![Receipt QR](Screenshots/09_receiptqr.png) | |

## UML diagrams

### Use-case map

```mermaid
flowchart LR
    Cashier((Cashier)) --> UC1[Create sale transaction]
    Cashier --> UC2[Select products and set quantities]
    Cashier --> UC3[Apply discount and choose payment method]
    Cashier --> UC4[Print/view QR-verified receipt]
    Cashier --> UC4a[Scan item QR or enter SKU]
    Cashier --> UC4b[Generate printable item QR label]
    UC4a --> UC1
    UC4b --> UC6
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
    class QrService {
        +Encode(payload) Bitmap
        +Decode(bitmap) string
        +ItemPayload(product) string
        +ReceiptPayload(saleRow) string
        +ReceiptImage(text, invoice, qr) Bitmap
    }
    class ReceiptForm {
        +SaveReceiptPNG()
        +PrintReceipt()
    }
    class ItemQrForm {
        +SaveLabelPNG()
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
    POSForm ..> QrService : decodes item QR
    ReceiptForm ..> QrService : encodes verified receipt QR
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
    alt scanned item QR or typed SKU
        POS->>POS: Decode payload / extract SKU
        POS->>DB: SELECT product by SKU
        DB-->>POS: Matching product
        POS->>POS: Add matching product to cart
    end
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

To verify the QR encoder/decoder round-trip without opening the UI:

```powershell
dotnet run -- --qrselftest
```

## Distribution

Download `NexaMartPOS_v1.2_win-x64.zip` from the [Releases](../../releases) page, extract it and run `NexaMartPOS.exe`. It is a self-contained single-file build (`publish/win-x64/NexaMartPOS.exe`) — no .NET install or separate SQLite DLLs are required. On first launch it creates its own `Data/nexamart.db` next to the exe.

## Project layout

```text
NexaMartPOS/
  Program.cs            Application entry point, startup DB initialisation
  MainForm.cs           MDI container, MenuStrip, ToolStrip, StatusStrip, capture mode
  DashboardForm.cs      KPI cards, GDI+ chart, recent transactions
  ProductsForm.cs       TreeView + ListView inventory browser
  POSForm.cs            Cart, VAT/discount, QR scan box, atomic CompleteSale
  CustomersForm.cs      Customer grid and purchase history
  TransactionsForm.cs   Date-filtered sales history and line items
  ReportsForm.cs        TreeView-driven SQL reports
  RestockForm.cs        Supplier receipts and movement audit
  Dialogs.cs            Edit dialogs, QR receipt, item QR label, help
  QrService.cs          QRCoder/ZXing wrapper, signed payloads, receipt/label rendering
  Database.cs           SQLite connection helpers, schema loader, seed data
  Models.cs             Domain models
  Theme.cs              Colours, fonts, generated icons, shared control styling
  LocaleService.cs      Currency, date, VAT and shop identity formatting
  PosSaleService.cs     Sale totals, payment allocation, atomic sale completion, stock override
  HeldSaleService.cs    Held sale persistence and resume
  PaymentForm.cs        Touch-friendly split payment / change due checkout
  AppSession.cs         Signed-in cashier and admin flag
  schema.sql            Relational schema, constraints and indexes
  Screenshots/          Nine captured application windows (including QR views)
  build_report.py       Regenerates the assignment PDF from source + DB
```

## Documentation

- Full assignment report (design decisions, code listings, screenshots): `docs/NexaMartPOS_Assignment_Report.pdf`
- Contributing: [CONTRIBUTING.md](CONTRIBUTING.md)
- Security policy: [SECURITY.md](SECURITY.md)
- License: [MIT](LICENSE)

## Tests / verification

`dotnet build` completes with 0 warnings and 0 errors. The xUnit suite covers sale totals, discount clamping and payment allocation (`Tests/SaleServiceTests.cs`). `dotnet run -- --qrselftest` verifies that item and receipt QR payloads survive encode → decode unchanged. First-run seed data: 8 categories, 19 products, 5 customers, 9 sales, 27 sale items and 27 stock movements. A manual end-to-end test is described in section 6 of the PDF report.

## License

Released under the MIT License. See [LICENSE](LICENSE).
