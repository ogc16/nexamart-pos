from pathlib import Path
from xml.sax.saxutils import escape
import sqlite3

from reportlab.lib import colors
from reportlab.lib.enums import TA_CENTER, TA_LEFT
from reportlab.lib.pagesizes import A4, landscape
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import mm
from reportlab.pdfgen import canvas as pdf_canvas
from reportlab.platypus import (
    Image,
    PageBreak,
    Paragraph,
    Preformatted,
    SimpleDocTemplate,
    Spacer,
    Table,
    TableStyle,
)

ROOT = Path(__file__).resolve().parent
OUTPUT = ROOT.parent / "NexaMartPOS_Assignment_Report.pdf"
SCREENSHOTS = ROOT / "Screenshots"
DATABASE = ROOT / "bin" / "Debug" / "net10.0-windows" / "Data" / "nexamart.db"

NAVY = colors.HexColor("#113E70")
TEAL = colors.HexColor("#009191")
LIGHT = colors.HexColor("#F3F6FA")
GREY = colors.HexColor("#6B7280")
BORDER = colors.HexColor("#DBE2EA")

styles = getSampleStyleSheet()
body = ParagraphStyle(
    "BodyJKUAT", parent=styles["BodyText"], fontName="Helvetica", fontSize=9.5,
    leading=13.5, textColor=colors.HexColor("#1F2937"), spaceAfter=6,
)
small = ParagraphStyle(
    "SmallJKUAT", parent=body, fontSize=8, leading=11, textColor=GREY,
)
heading1 = ParagraphStyle(
    "H1JKUAT", parent=styles["Heading1"], fontName="Helvetica-Bold", fontSize=15,
    leading=19, textColor=NAVY, spaceBefore=10, spaceAfter=8,
)
heading2 = ParagraphStyle(
    "H2JKUAT", parent=styles["Heading2"], fontName="Helvetica-Bold", fontSize=11,
    leading=14, textColor=TEAL, spaceBefore=8, spaceAfter=5,
)
cover_title = ParagraphStyle(
    "CoverTitle", fontName="Helvetica-Bold", fontSize=28, leading=34,
    textColor=colors.white, alignment=TA_CENTER,
)
cover_sub = ParagraphStyle(
    "CoverSub", fontName="Helvetica", fontSize=13, leading=18,
    textColor=colors.HexColor("#D6E8F5"), alignment=TA_CENTER,
)
caption = ParagraphStyle(
    "CaptionJKUAT", parent=small, alignment=TA_CENTER, textColor=NAVY, spaceAfter=10,
)
code_style = ParagraphStyle(
    "CodeJKUAT", fontName="Courier", fontSize=6.3, leading=7.7,
    textColor=colors.HexColor("#243447"), backColor=colors.HexColor("#F7F9FC"),
    borderPadding=4, leftIndent=2, spaceAfter=8,
)


def para(text, style=body):
    return Paragraph(escape(text).replace("\n", "<br/>"), style)


def wrap_code(text, limit=180):
    result = []
    for raw in text.splitlines():
        line = raw.rstrip()
        while len(line) > limit:
            cut = line.rfind(" ", 0, limit)
            if cut < limit // 2:
                cut = limit
            result.append(line[:cut])
            line = "    " + line[cut:].strip()
        result.append(line)
    return "\n".join(result)


def code_block(path):
    text = path.read_text(encoding="utf-8")
    return Preformatted(wrap_code(text), code_style)


def data_table(rows, widths):
    table = Table(rows, colWidths=widths, repeatRows=1)
    table.setStyle(
        TableStyle(
            [
                ("BACKGROUND", (0, 0), (-1, 0), NAVY),
                ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
                ("FONTNAME", (0, 0), (-1, 0), "Helvetica-Bold"),
                ("FONTSIZE", (0, 0), (-1, -1), 8.5),
                ("LEADING", (0, 0), (-1, -1), 11),
                ("VALIGN", (0, 0), (-1, -1), "TOP"),
                ("GRID", (0, 0), (-1, -1), 0.4, BORDER),
                ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, LIGHT]),
                ("LEFTPADDING", (0, 0), (-1, -1), 6),
                ("RIGHTPADDING", (0, 0), (-1, -1), 6),
                ("TOPPADDING", (0, 0), (-1, -1), 4),
                ("BOTTOMPADDING", (0, 0), (-1, -1), 4),
            ]
        )
    )
    return table


def page_decorations(canvas_object, document):
    canvas_object.saveState()
    canvas_object.setFont("Helvetica", 7.5)
    canvas_object.setFillColor(GREY)
    canvas_object.drawString(36, 24, "NexaMart POS - Application Programming II Assignment")
    canvas_object.drawRightString(landscape(A4)[0] - 36, 24, "Page %d" % document.page)
    canvas_object.setStrokeColor(BORDER)
    canvas_object.line(36, 34, landscape(A4)[0] - 36, 34)
    canvas_object.restoreState()


def cover_decorations(canvas_object, document):
    width, height = landscape(A4)
    canvas_object.saveState()
    canvas_object.setFillColor(NAVY)
    canvas_object.rect(0, height - 165, width, 165, stroke=0, fill=1)
    canvas_object.setFillColor(TEAL)
    canvas_object.rect(0, height - 172, width, 7, stroke=0, fill=1)
    canvas_object.restoreState()


story = []

# ---------------------------------------------------------------- cover
story.append(Spacer(1, 52 * mm))
story.append(para("NEXAMART POS", cover_title))
story.append(para("A Windows Forms Retail Transaction Processing System", cover_sub))
story.append(Spacer(1, 22 * mm))

cover_rows = [
    ["Course", "Application Programming II (C# / .NET Windows Forms)"],
    ["Institution", "JKUAT"],
    ["Submitted by", "[Your Name]"],
    ["Registration No.", "[Your Registration Number]"],
    ["Project folder", "NexaMartPOS"],
    ["Deliverable", "Running application + source code + screenshots + this report"],
]
cover_table = Table(cover_rows, colWidths=[150, 480])
cover_table.setStyle(
    TableStyle(
        [
            ("FONTNAME", (0, 0), (0, -1), "Helvetica-Bold"),
            ("FONTNAME", (1, 0), (1, -1), "Helvetica"),
            ("FONTSIZE", (0, 0), (-1, -1), 10),
            ("TEXTCOLOR", (0, 0), (0, -1), NAVY),
            ("TEXTCOLOR", (1, 0), (1, -1), colors.HexColor("#1F2937")),
            ("BACKGROUND", (0, 0), (-1, -1), colors.white),
            ("BOX", (0, 0), (-1, -1), 0.8, BORDER),
            ("INNERGRID", (0, 0), (-1, -1), 0.4, BORDER),
            ("TOPPADDING", (0, 0), (-1, -1), 7),
            ("BOTTOMPADDING", (0, 0), (-1, -1), 7),
            ("LEFTPADDING", (0, 0), (-1, -1), 10),
        ]
    )
)
story.append(cover_table)
story.append(Spacer(1, 14 * mm))
story.append(
    para(
        "Note: replace the two bracketed fields above with your own details before submission.",
        small,
    )
)
story.append(PageBreak())

# ---------------------------------------------------------------- 1
story.append(para("1. The Real-Life Problem", heading1))
story.append(
    para(
        "A small retail shop writes sales on paper. Three problems follow: totals and VAT are "
        "calculated by hand, stock levels are only discovered when an item is missing on the shelf, "
        "and there is no reliable record of who bought what or how much money was taken on a given day. "
        "NexaMart POS replaces the paper book with a single desktop application that records each sale "
        "as a transaction, updates stock immediately, prints a receipt, and produces reports."
    )
)
story.append(para("Objectives", heading2))
for objective in [
    "Record a sale with several line items, a customer, a payment method and VAT as ONE atomic database transaction.",
    "Keep a permanent audit trail of every stock movement (sale or supplier delivery).",
    "Provide an MDI workspace with separate forms for dashboard, products, sales, customers, history, reports and restocking.",
    "Use standard WinForms controls required by the assignment: ListView, ImageList, TreeView, menus, toolbars and scrollable panels.",
    "Deliver a consistent, attractive and usable interface with validation and clear feedback.",
]:
    story.append(para("• " + objective))

story.append(para("2. Requirement Coverage", heading1))
coverage = [
    ["Requirement", "How it is satisfied", "Evidence"],
    [
        "a) Real-life transaction processing",
        "Point of Sale posts Sale + SaleItems + StockMovements and reduces stock atomically; restock posts a second transaction type.",
        "POSForm.CompleteSale, RestockForm.PostReceipt; screenshot 03",
    ],
    [
        "b) MDI + at least 3 child forms",
        "MainForm is IsMdiContainer; 7 child forms: Dashboard, Products, POS, Customers, Transactions, Reports, Restock.",
        "MainForm.OpenChild; screenshots 01-07",
    ],
    [
        "c) ListView, ImageList, TreeView, menus, toolbar, scroll bars",
        "ListViews with ImageList icons, category/report TreeViews, MenuStrip, ToolStrip, ContextMenuStrip, AutoScroll panels and multiline ScrollBars.",
        "Theme.cs; ProductsForm, PosForm, ReportsForm, HelpForm",
    ],
    [
        "d) Relational database, save and retrieve",
        "SQLite file nexamart.db with 6 related tables, foreign keys, CHECK constraints and indexes; all screens read from and write to it.",
        "schema.sql, Database.cs; six populated tables",
    ],
    [
        "e) Look and feel / usability",
        "Segoe UI typography, navy/teal palette, generated icons, docked panels, supermarket-style scan/quick-tile checkout, colour-coded low stock, shortcuts and validation.",
        "Theme.cs and all screenshots",
    ],
    [
        "f) QR item scanning and QR receipts",
        "QRCoder generates SKU labels and signed receipt QRs; ZXing.Net decodes scans from keyboard wedge input or image files; receipts can be saved as PNG or printed.",
        "QrService.cs, POSForm.cs, Dialogs.cs; screenshots 08-09",
    ],
]
story.append(data_table(coverage, [150, 380, 240]))

# ---------------------------------------------------------------- 3
story.append(para("3. Decisions and Explanations, Step by Step", heading1))
decisions = [
    (
        "1. Choice of problem",
        "I chose a retail point-of-sale system because it naturally involves a transaction: money is "
        "exchanged, stock moves and an audit record must exist. It is also easy to demonstrate with "
        "realistic data (products, customers, receipts).",
    ),
    (
        "2. Choice of technology",
        "C# with .NET Windows Forms was chosen because the course is Windows Forms based. SQLite was "
        "chosen over a server database so the marker can run the program by double-clicking it; no server "
        "installation, username or password is required, yet it is a true relational engine with SQL, "
        "foreign keys and transactions.",
    ),
    (
        "3. MDI structure",
        "One parent window owns the menu, toolbar and status bar. Each task lives in its own maximized "
        "child form. This avoids one huge form, keeps navigation consistent and makes it obvious that the "
        "application has more than three child forms.",
    ),
    (
        "4. Single child-instance policy",
        "MainForm.OpenChild searches MdiChildren by type before creating a form. Clicking 'Products' twice "
        "activates the existing window instead of opening a duplicate. Each child is maximized so the UI "
        "looks like one coherent application rather than overlapping windows.",
    ),
    (
        "5. Control selection",
        "ListViews display tabular data with small and large ImageList icons; a TreeView gives hierarchical "
        "navigation in Products (categories) and Reports; MenuStrip and ToolStrip give two navigation paths; "
        "ContextMenuStrip gives right-click actions; AutoScroll panels and multiline text boxes with "
        "ScrollBars.Both handle content that exceeds the window.",
    ),
    (
        "6. Icons without external image files",
        "Theme.Icon draws rounded, colour-coded tiles with a letter glyph at runtime using GDI+. This keeps "
        "the project self-contained (no missing image resources) and gives every module a consistent visual identity.",
    ),
    (
        "7. Relational schema",
        "Categories -> Products and Customers -> Sales are one-to-many; Sales -> SaleItems and Products -> "
        "StockMovements are one-to-many. SaleItems stores ProductName and UnitPrice as well as ProductId so "
        "an old receipt stays accurate even if a product is later renamed or repriced.",
    ),
    (
        "8. Atomic sale processing",
        "A sale writes four kinds of change: header, items, stock updates and movement log. All of them share "
        "one SqliteTransaction. The stock UPDATE includes 'StockLevel >= quantity' in its WHERE clause; if "
        "zero rows are updated the code throws, the catch block rolls back, and the user is told that nothing "
        "was saved. This prevents overselling and half-written sales.",
    ),
    (
        "9. Money calculations",
        "Discount is clamped to the subtotal, VAT is 16% of the discounted amount, and all money values use "
        "decimal rather than double. Values are rounded to two decimals before storage and displayed with a "
        "KSh prefix and thousands separators.",
    ),
    (
        "10. Seed data",
        "On first run the database is created from an embedded schema.sql and seeded with 8 categories, "
        "19 products, 5 customers and 9 sales spread over the last 9 days. Reports, charts and history are "
        "therefore meaningful immediately, without the marker having to enter test data.",
    ),
    (
        "11. Validation and integrity feedback",
        "Forms validate empty names, empty carts, selected records and stock availability. Deleting a product "
        "or customer referenced by sales is caught and explained as a referential-integrity rule rather than "
        "showing a raw SQL exception.",
    ),
    (
        "12. Reproducible screenshots",
        "A hidden '--capture=<folder>' command-line mode opens each child form on a timer and copies the real "
        "window to PNG. This is how the screenshots in section 6 were produced: they are actual running "
        "application captures, not mock-ups.",
    ),
    (
        "13. Report layout",
        "This PDF was assembled with reportlab from the real source files and the real database, so code "
        "listings cannot drift out of sync with the submitted project. Long source lines are wrapped for "
        "printing with four-space continuation indents.",
    ),
    (
        "14. QR decisions",
        "Item QR payloads use a short prefix plus SKU (NEXAMART:ITEM:<SKU>) so a scan is unambiguous and "
        "maps directly to the Products.Sku unique key. Keyboard-wedge scanners are treated as fast text "
        "entry followed by Enter; image scanning uses ZXing.Net for shops without a scanner. Receipt QRs "
        "carry invoice, timestamp, total and a six-byte SHA-256 fingerprint so a printed receipt can be "
        "checked without exposing customer details. GDI+ rows are copied without stride padding before "
        "ZXing decodes them, which was verified by an encode/decode self-test.",
    ),
    (
        "15. Supermarket-style usability",
        "The Point of Sale was tuned for a cashier standing at a counter: the scan box is focused on open, "
        "category chips and six top-selling tiles reduce browsing, +/- buttons avoid keyboard entry errors, "
        "the cart count and total are always visible, and F2/F3 map to pay and re-scan. The existing navy/teal "
        "identity was kept; only spacing, control size and action hierarchy changed.",
    ),
]
for title, text in decisions:
    story.append(para(title, heading2))
    story.append(para(text))

# ---------------------------------------------------------------- 4
story.append(para("4. System Design", heading1))
story.append(para("MDI child forms", heading2))
children = [
    ["Child form", "Purpose", "Key controls"],
    ["DashboardForm", "KPI cards, 7-day bar chart, recent sales, quick actions", "GDI+ chart, ListView, FlowLayoutPanel"],
    ["ProductsForm", "Browse/filter/add/edit/delete products and see low stock", "TreeView, ListView, ImageList, ToolStrip, ContextMenuStrip"],
    ["POSForm", "Create a sale: scan/quick tiles, category filters, stepper cart, discount, VAT, payment and QR receipt", "FlowLayoutPanel, ListView, DataGridView, ComboBox, NumericUpDown, buttons"],
    ["CustomersForm", "Maintain customers and view their purchase history", "DataGridView, ListView, AutoScroll panel"],
    ["TransactionsForm", "Filter and inspect past sales and line items", "DateTimePicker, ListView, split view"],
    ["ReportsForm", "Six SQL reports selected from a tree", "TreeView, ImageList, DataGridView"],
    ["RestockForm", "Post supplier deliveries and show movement log", "ComboBox, NumericUpDown, ListView"],
]
story.append(data_table(children, [125, 320, 325]))

story.append(para("Sale transaction sequence", heading2))
story.append(
    para(
        "1) User adds products by clicking, by scanning an item QR (or typing its SKU), or by decoding a "
        "QR image; totals are recalculated on every edit. "
        "2) Complete Sale opens a connection and BEGIN TRANSACTION. "
        "3) NextInvoice generates an invoice number inside that transaction to avoid duplicates. "
        "4) The Sales header is inserted. "
        "5) For each cart line: stock is decremented with a guarded UPDATE; SaleItems is inserted; "
        "StockMovements is inserted. "
        "6) COMMIT makes all changes visible at once. Any exception triggers ROLLBACK. "
        "7) The cart is cleared and a formatted receipt is displayed."
    )
)

story.append(para("Database relationships", heading2))
relations = [
    ["Parent", "Child", "Relationship", "Effect"],
    ["Categories", "Products", "1 : many", "Products are grouped into categories in the TreeView."],
    ["Customers", "Sales", "1 : many", "Customer history and lifetime spend are computed with JOIN/GROUP BY."],
    ["Sales", "SaleItems", "1 : many (ON DELETE CASCADE)", "A receipt keeps an exact snapshot of each line."],
    ["Products", "StockMovements", "1 : many", "Every sale or delivery has an audit trail."],
]
story.append(data_table(relations, [110, 120, 190, 350]))

# ---------------------------------------------------------------- 5
story.append(PageBreak())
story.append(para("5. Screenshots of the Running Application", heading1))
story.append(
    para(
        "All images below were captured from the compiled application at 1280x720 logical resolution "
        "(1942x1030 physical pixels) while each MDI child form was active."
    )
)
captions = {
    "01_dashboard.png": "Screenshot 1 - MDI parent with Dashboard: menu, toolbar, status bar, KPI cards, 7-day chart and recent sales.",
    "02_products.png": "Screenshot 2 - Products: category TreeView, searched ListView with ImageList icons and low-stock highlighting.",
    "03_pos.png": "Screenshot 3 - Point of Sale: scan-first search, category chips, quick tiles, stepper cart, discount/VAT/total panel and large pay button.",
    "04_customers.png": "Screenshot 4 - Customers: DataGridView with lifetime spend and a scrollable purchase-history pane.",
    "05_transactions.png": "Screenshot 5 - Sales History: date filter, transaction list, line items and receipt action.",
    "06_reports.png": "Screenshot 6 - Report Center: TreeView navigation driving a SQL report in a DataGridView.",
    "07_restock.png": "Screenshot 7 - Receive Stock: supplier receipt form and the stock-movement audit list.",
    "08_itemqr.png": "Screenshot 8 - Item QR: generated QR label for the selected product, ready to save and print.",
    "09_receiptqr.png": "Screenshot 9 - QR receipt: formatted receipt with a signed verification QR and save/print actions.",
}
for filename, text in captions.items():
    path = SCREENSHOTS / filename
    if path.exists():
        image = Image(str(path))
        image.drawWidth = 770
        image.drawHeight = 770 * image.imageHeight / image.imageWidth
        story.append(image)
        story.append(para(text, caption))

# ---------------------------------------------------------------- 6
story.append(PageBreak())
story.append(para("6. Build, Run and Verification", heading1))
story.append(para("Build and run", heading2))
story.append(
    para(
        "Open a terminal in the NexaMartPOS folder and run: dotnet build, then dotnet run (or run "
        "bin/Debug/net10.0-windows/NexaMartPOS.exe). The database is created automatically on first "
        "launch in bin/Debug/net10.0-windows/Data/nexamart.db. To reproduce the screenshots, run: "
        "NexaMartPOS.exe --capture=Screenshots. Run NexaMartPOS.exe --qrselftest to check that item and "
        "receipt QR payloads survive encoding and decoding. For distribution, a self-contained single-file "
        "build is provided at publish/win-x64/NexaMartPOS.exe (also zipped as NexaMartPOS_v1.2_win-x64.zip); "
        "it needs no .NET installation and creates its database on first run."
    )
)
story.append(para("Verification performed", heading2))
counts = {}
try:
    connection = sqlite3.connect(str(DATABASE))
    for table in ["Categories", "Products", "Customers", "Sales", "SaleItems", "StockMovements"]:
        counts[table] = connection.execute("SELECT COUNT(1) FROM " + table).fetchone()[0]
    connection.close()
except sqlite3.Error:
    counts = {}

verification = [["Check", "Result"]]
verification.append(["dotnet build", "Succeeded - 0 warnings, 0 errors"])
verification.append(["--qrselftest", "Item and receipt QR round-trips passed"])
for table, count in counts.items():
    verification.append([table + " rows", str(count)])
verification.append(["Screenshots captured", "9 PNG files, actual application windows"])
verification.append(["Report generation", "Built directly from the submitted source files"])
story.append(data_table(verification, [300, 470]))
story.append(Spacer(1, 6))
story.append(
    para(
        "Manual test suggestion: open New Sale, add two products, change a quantity, set a discount, "
        "choose M-Pesa and click Complete Sale. The invoice appears, stock falls by the sold quantities, "
        "the sale appears in Sales History, and the movement log records two negative changes. "
        "To test QR scanning, select a product, press Item QR, save the label, then scan it (or press "
        "From Image and open the saved PNG) and confirm the item is added. To test rollback, reduce a "
        "product's stock to zero in Products and try to sell it: the GUI blocks the add."
    )
)

# ---------------------------------------------------------------- 7
story.append(PageBreak())
story.append(para("7. Complete Source Code", heading1))
story.append(
    para(
        "The listings below are the exact files in the NexaMartPOS project. They are ordered from "
        "project configuration and data layer to user interface."
    )
)
files = [
    "NexaMartPOS.csproj",
    "Program.cs",
    "schema.sql",
    "Models.cs",
    "Database.cs",
    "Theme.cs",
    "MainForm.cs",
    "DashboardForm.cs",
    "ProductsForm.cs",
    "POSForm.cs",
    "CustomersForm.cs",
    "TransactionsForm.cs",
    "ReportsForm.cs",
    "RestockForm.cs",
    "Dialogs.cs",
    "QrService.cs",
]
for filename in files:
    path = ROOT / filename
    if not path.exists():
        continue
    story.append(para("File: " + filename, heading2))
    story.append(para(str(path.relative_to(ROOT.parent)) + "   |   " + str(len(path.read_text(encoding="utf-8").splitlines())) + " lines", small))
    story.append(code_block(path))

story.append(PageBreak())
story.append(para("8. Conclusion", heading1))
story.append(
    para(
        "NexaMart POS solves a concrete transaction-processing problem with a compiled Windows Forms "
        "application. It provides seven MDI child forms, all required control types, a relational SQLite "
        "database with referential integrity, and atomic sales processing with rollback protection. "
        "The consistent visual theme, validation messages, keyboard shortcuts and generated receipt make "
        "it usable as well as functionally complete."
    )
)

document = SimpleDocTemplate(
    str(OUTPUT),
    pagesize=landscape(A4),
    leftMargin=36,
    rightMargin=36,
    topMargin=42,
    bottomMargin=42,
    title="NexaMart POS - Windows Forms Assignment Report",
    author="Application Programming II",
)


def first_page(canvas_object, doc):
    cover_decorations(canvas_object, doc)
    canvas_object.setFont("Helvetica", 8)
    canvas_object.setFillColor(colors.white)
    canvas_object.drawCentredString(landscape(A4)[0] / 2, landscape(A4)[1] - 118, "WINDOWS FORMS  •  MDI  •  SQLITE TRANSACTIONS")


document.build(
    story,
    onFirstPage=first_page,
    onLaterPages=page_decorations,
)
print("Created:", OUTPUT)
print("Size (KB):", round(OUTPUT.stat().st_size / 1024, 1))
