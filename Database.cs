using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public static class Database
{
    private static readonly string DataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
    public static string DatabasePath { get; } = Path.Combine(DataDirectory, "nexamart.db");
    public static string ConnectionString => $"Data Source={DatabasePath};Foreign Keys=True;Pooling=True;";

    public static SqliteConnection Open()
    {
        SqliteConnection connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    public static void Initialize()
    {
        Directory.CreateDirectory(DataDirectory);
        using SqliteConnection connection = Open();

        using Stream stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("NexaMartPOS.schema.sql");
        if (stream == null) throw new InvalidOperationException("Embedded schema.sql was not found.");

        using StreamReader reader = new StreamReader(stream);
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = reader.ReadToEnd();
            command.ExecuteNonQuery();
        }

        ApplyMigrations(connection);
        SeedIfEmpty(connection);
        AuthService.EnsureSeedUsers();
    }

    private static void ApplyMigrations(SqliteConnection connection)
    {
        void TryExecute(string sql)
        {
            try
            {
                using SqliteCommand command = connection.CreateCommand();
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
            catch
            {
                // Idempotent migration: column/table already exists or not applicable.
            }
        }

        // Users: an early build created a PasswordHash table. Upgrade it in place
        // to the PIN-based schema without losing accounts.
        EnsureUsersSchema(connection);

        // Product/catalog extensions
        TryExecute("ALTER TABLE Products ADD COLUMN Barcode TEXT NOT NULL DEFAULT '';");
        TryExecute("ALTER TABLE Products ADD COLUMN DepartmentId INTEGER NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE Products ADD COLUMN TaxCategoryId INTEGER NOT NULL DEFAULT 1;");
        TryExecute("ALTER TABLE Products ADD COLUMN Unit TEXT NOT NULL DEFAULT 'each';");
        TryExecute("ALTER TABLE Products ADD COLUMN IsWeighted INTEGER NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE Products ADD COLUMN IsAgeRestricted INTEGER NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE Products ADD COLUMN MinAge INTEGER NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE Products ADD COLUMN IsSnapEligible INTEGER NOT NULL DEFAULT 1;");
        TryExecute("ALTER TABLE Products ADD COLUMN DepositAmount REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE Products ADD COLUMN IsActive INTEGER NOT NULL DEFAULT 1;");

        // Sale extensions
        TryExecute("ALTER TABLE Sales ADD COLUMN RegisterId INTEGER NOT NULL DEFAULT 1;");
        TryExecute("ALTER TABLE Sales ADD COLUMN ShiftId INTEGER NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE Sales ADD COLUMN Status TEXT NOT NULL DEFAULT 'Completed';");
        TryExecute("ALTER TABLE Sales ADD COLUMN VoidReason TEXT NOT NULL DEFAULT '';");
        TryExecute("ALTER TABLE Sales ADD COLUMN RefundedTotal REAL NOT NULL DEFAULT 0;");

        // Sale line snapshots
        TryExecute("ALTER TABLE SaleItems ADD COLUMN Discount REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE SaleItems ADD COLUMN Tax REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE SaleItems ADD COLUMN Deposit REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE SaleItems ADD COLUMN PromoName TEXT NOT NULL DEFAULT '';");
        TryExecute("ALTER TABLE SaleItems ADD COLUMN CostAtSale REAL NOT NULL DEFAULT 0;");

        // Payment transaction lifecycle
        TryExecute("ALTER TABLE Payments ADD COLUMN Status TEXT NOT NULL DEFAULT 'Captured';");
        TryExecute("ALTER TABLE Payments ADD COLUMN Provider TEXT NOT NULL DEFAULT 'Internal';");
        TryExecute("ALTER TABLE Payments ADD COLUMN ExternalRef TEXT NOT NULL DEFAULT '';");

        // Held sale line extensions
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN Discount REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN Tax REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN Deposit REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN UnitDeposit REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN PromoName TEXT NOT NULL DEFAULT '';");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN CostAtSale REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN TaxCategoryId INTEGER NOT NULL DEFAULT 1;");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN IsAgeRestricted INTEGER NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN MinAge INTEGER NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE HeldSaleItems ADD COLUMN IsSnapEligible INTEGER NOT NULL DEFAULT 1;");

        // Promotion extensions
        TryExecute("ALTER TABLE Promotions ADD COLUMN MinAmount REAL NOT NULL DEFAULT 0;");
        TryExecute("ALTER TABLE Promotions ADD COLUMN CouponCode TEXT NOT NULL DEFAULT '';");
        TryExecute("ALTER TABLE Promotions ADD COLUMN Priority INTEGER NOT NULL DEFAULT 0;");

        // Refund extensions
        TryExecute("ALTER TABLE Refunds ADD COLUMN RefundMethod TEXT NOT NULL DEFAULT 'Original';");

        // Store credits
        TryExecute(@"CREATE TABLE IF NOT EXISTS StoreCredits (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            CustomerId INTEGER NOT NULL DEFAULT 0,
            Code TEXT NOT NULL UNIQUE,
            Amount REAL NOT NULL DEFAULT 0,
            Balance REAL NOT NULL DEFAULT 0,
            Reason TEXT NOT NULL DEFAULT '',
            CreatedAt TEXT NOT NULL,
            UpdatedAt TEXT NOT NULL,
            IsActive INTEGER NOT NULL DEFAULT 1
        );");

        // Settings defaults for new features
        TryExecute("INSERT OR IGNORE INTO Settings(Key, Value) VALUES('StoreState', 'CA');");
        TryExecute("INSERT OR IGNORE INTO Settings(Key, Value) VALUES('StoreCity', '');");
        TryExecute("INSERT OR IGNORE INTO Settings(Key, Value) VALUES('DefaultTaxCategoryId', '1');");
        TryExecute("INSERT OR IGNORE INTO Settings(Key, Value) VALUES('AgeVerificationEnabled', '1');");

        // Ensure default register/shift exist for single-store MVP
        TryExecute("INSERT OR IGNORE INTO Registers(Id, Name, Location, IsActive) VALUES(1, 'Register 1', 'Front Counter', 1);");
        TryExecute(@"INSERT OR IGNORE INTO Shifts(Id, RegisterId, Cashier, OpenedAt, OpeningFloat, Status)
                     VALUES(1, 1, 'System', datetime('now','localtime'), 0, 'Closed');");
    }

    private static void EnsureUsersSchema(SqliteConnection connection)
    {
        bool exists;
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' AND name='Users'";
            exists = command.ExecuteScalar() != null;
        }
        if (!exists) return;

        HashSet<string> columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (SqliteCommand command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(Users);";
            using SqliteDataReader reader = command.ExecuteReader();
            while (reader.Read()) columns.Add(reader.GetString(1));
        }

        bool current = columns.Contains("DisplayName")
            && columns.Contains("PinHash")
            && columns.Contains("Role")
            && columns.Contains("LastLoginAt")
            && !columns.Contains("PasswordHash");
        if (current) return;

        string pinSource = columns.Contains("PinHash") ? "PinHash"
            : columns.Contains("PasswordHash") ? "PasswordHash"
            : "''";
        string displaySource = columns.Contains("DisplayName") ? "DisplayName" : "Username";
        string roleSource = columns.Contains("Role") ? "Role" : "'Cashier'";
        string lastLoginSource = columns.Contains("LastLoginAt") ? "LastLoginAt" : "''";
        string activeSource = columns.Contains("IsActive") ? "IsActive" : "1";
        string createdSource = columns.Contains("CreatedAt") ? "CreatedAt" : "datetime('now','localtime')";

        using SqliteTransaction transaction = connection.BeginTransaction();
        try
        {
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = @"CREATE TABLE Users_new (
                    Id          INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username    TEXT    NOT NULL UNIQUE,
                    DisplayName TEXT    NOT NULL DEFAULT '',
                    PinHash     TEXT    NOT NULL,
                    Role        TEXT    NOT NULL DEFAULT 'Cashier',
                    IsActive    INTEGER NOT NULL DEFAULT 1,
                    LastLoginAt TEXT    NOT NULL DEFAULT '',
                    CreatedAt   TEXT    NOT NULL
                );";
                command.ExecuteNonQuery();
            }

            using (SqliteCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = $@"INSERT INTO Users_new(Id, Username, DisplayName, PinHash, Role, IsActive, LastLoginAt, CreatedAt)
                    SELECT Id, Username, {displaySource}, {pinSource}, {roleSource}, {activeSource}, {lastLoginSource}, {createdSource}
                    FROM Users;";
                command.ExecuteNonQuery();
            }

            using (SqliteCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "DROP TABLE Users; ALTER TABLE Users_new RENAME TO Users;";
                command.ExecuteNonQuery();
            }

            using (SqliteCommand command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "CREATE INDEX IF NOT EXISTS idx_users_username ON Users(Username);";
                command.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public static DataTable Query(string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        bind?.Invoke(command);
        using SqliteDataReader reader = command.ExecuteReader();
        DataTable table = new DataTable();
        table.Load(reader);
        return table;
    }

    public static object Scalar(string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        bind?.Invoke(command);
        return command.ExecuteScalar();
    }

    public static int Execute(string sql, Action<SqliteCommand> bind = null)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        bind?.Invoke(command);
        return command.ExecuteNonQuery();
    }

    public static List<Product> GetProducts(string search = "", int categoryId = 0)
    {
        string sql = @"SELECT p.*, c.Name AS CategoryName FROM Products p
                       JOIN Categories c ON c.Id = p.CategoryId
                       WHERE (@search = '' OR p.Name LIKE '%' || @search || '%' OR p.Sku LIKE '%' || @search || '%' OR IFNULL(p.Barcode,'') LIKE '%' || @search || '%')
                         AND (@category = 0 OR p.CategoryId = @category)
                       ORDER BY p.Name";
        DataTable table = Query(sql, c =>
        {
            c.Parameters.AddWithValue("@search", search ?? "");
            c.Parameters.AddWithValue("@category", categoryId);
        });
        return table.AsEnumerable().Select(MapProduct).ToList();
    }

    public static List<Category> GetCategories()
    {
        return Query("SELECT Id, Name FROM Categories ORDER BY Name")
            .AsEnumerable()
            .Select(row => new Category
            {
                Id = row.Field<long>("Id").ToString().ToInt(),
                Name = row.Field<string>("Name")
            })
            .ToList();
    }

    public static List<Product> GetQuickItems(int count = 6)
    {
        string sql = @"SELECT p.*, c.Name AS CategoryName FROM Products p
                       JOIN Categories c ON c.Id = p.CategoryId
                       WHERE p.StockLevel > 0
                       ORDER BY (SELECT COUNT(1) FROM SaleItems si WHERE si.ProductId = p.Id) DESC, p.Name
                       LIMIT @count";
        return Query(sql, command => command.Parameters.AddWithValue("@count", count))
            .AsEnumerable()
            .Select(MapProduct)
            .ToList();
    }

    private static T Get<T>(DataRow row, string column, T fallback = default)
    {
        if (!row.Table.Columns.Contains(column) || row.IsNull(column)) return fallback;
        object value = row[column];
        try
        {
            if (value is T typed) return typed;
            return (T)Convert.ChangeType(value, typeof(T));
        }
        catch { return fallback; }
    }

    private static Product MapProduct(DataRow row)
    {
        return new Product
        {
            Id = Convert.ToInt32(Get<long>(row, "Id")),
            Name = Get<string>(row, "Name", string.Empty),
            Sku = Get<string>(row, "Sku", string.Empty),
            Barcode = Get<string>(row, "Barcode", string.Empty),
            CategoryId = Convert.ToInt32(Get<long>(row, "CategoryId")),
            CategoryName = Get<string>(row, "CategoryName", string.Empty),
            DepartmentId = Convert.ToInt32(Get<long>(row, "DepartmentId")),
            TaxCategoryId = Convert.ToInt32(Get<long>(row, "TaxCategoryId", 1)),
            Unit = Get<string>(row, "Unit", "each"),
            IsWeighted = Get<long>(row, "IsWeighted") == 1,
            IsAgeRestricted = Get<long>(row, "IsAgeRestricted") == 1,
            MinAge = Convert.ToInt32(Get<long>(row, "MinAge")),
            IsSnapEligible = Get<long>(row, "IsSnapEligible", 1) == 1,
            DepositAmount = Convert.ToDecimal(Get<double>(row, "DepositAmount")),
            IsActive = Get<long>(row, "IsActive", 1) == 1,
            Price = Convert.ToDecimal(Get<double>(row, "Price")),
            Cost = Convert.ToDecimal(Get<double>(row, "Cost")),
            StockLevel = Convert.ToInt32(Get<long>(row, "StockLevel")),
            ReorderLevel = Convert.ToInt32(Get<long>(row, "ReorderLevel")),
            ImageKey = Get<string>(row, "ImageKey", "product")
        };
    }

    public static Product GetProductBySku(string sku)
    {
        string code = (sku ?? string.Empty).Trim();
        if (code.Length == 0) return null;
        return GetProducts(code).FirstOrDefault(product =>
            string.Equals(product.Sku, code, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(product.Barcode, code, StringComparison.OrdinalIgnoreCase));
    }

    public static List<Customer> GetCustomers(string search = "")
    {
        string sql = @"SELECT c.*, IFNULL(SUM(s.Total), 0) AS TotalSpend
                       FROM Customers c LEFT JOIN Sales s ON s.CustomerId = c.Id
                       WHERE (@search = '' OR c.Name LIKE '%' || @search || '%' OR c.Phone LIKE '%' || @search || '%')
                       GROUP BY c.Id ORDER BY c.Name";
        DataTable table = Query(sql, c => c.Parameters.AddWithValue("@search", search ?? ""));
        return table.AsEnumerable().Select(row => new Customer
        {
            Id = row.Field<long>("Id").ToString().ToInt(),
            Name = row.Field<string>("Name"),
            Phone = row.Field<string>("Phone"),
            Email = row.Field<string>("Email"),
            CreatedAt = row.Field<string>("CreatedAt"),
            TotalSpend = Convert.ToDecimal(row.Field<double>("TotalSpend"))
        }).ToList();
    }

    public static string NextDisplayInvoice()
    {
        string prefix = "INV-" + DateTime.Today.ToString("yyyyMMdd") + "-";
        long count = Convert.ToInt64(Scalar("SELECT COUNT(*) FROM Sales WHERE InvoiceNo LIKE @prefix",
            command => command.Parameters.AddWithValue("@prefix", prefix + "%")));
        return $"{prefix}{(count + 1):D3}";
    }

    public static string NextInvoice(SqliteConnection connection, SqliteTransaction transaction)
    {
        string today = DateTime.Today.ToString("yyyyMMdd");
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COUNT(*) FROM Sales WHERE InvoiceNo LIKE @prefix";
        command.Parameters.AddWithValue("@prefix", "INV-" + today + "-%");
        long sequence = Convert.ToInt64(command.ExecuteScalar()) + 1;
        return $"INV-{today}-{sequence:D3}";
    }

    private static void SeedIfEmpty(SqliteConnection connection)
    {
        if (Convert.ToInt32(ExecuteOn(connection, "SELECT COUNT(*) FROM Products")) > 0) return;

        using SqliteTransaction transaction = connection.BeginTransaction();

        void Run(string sql, Action<SqliteCommand> bind = null)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            bind?.Invoke(command);
            command.ExecuteNonQuery();
        }

        long RunScalar(string sql, Action<SqliteCommand> bind)
        {
            using SqliteCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            bind?.Invoke(command);
            return Convert.ToInt64(command.ExecuteScalar());
        }

        string[] categories =
        {
            "Beverages", "Snacks", "Groceries", "Personal Care",
            "Household", "Stationery", "Electronics", "Fresh Produce"
        };
        for (int i = 0; i < categories.Length; i++)
        {
            int id = i + 1;
            Run("INSERT INTO Categories(Id, Name) VALUES(@id, @name)", c =>
            {
                c.Parameters.AddWithValue("@id", id);
                c.Parameters.AddWithValue("@name", categories[i]);
            });
        }

        (string name, string sku, int category, double price, double cost, int stock, int reorder, string icon)[] products =
        {
            ("Coca-Cola 500ml",       "BEV-001", 1, 120,  80, 42, 10, "drink"),
            ("Mineral Water 1L",      "BEV-002", 1,  60,  35, 55, 12, "drink"),
            ("Fresh Orange Juice",    "BEV-003", 1, 180, 120, 20,  8, "drink"),
            ("Chocolate Biscuits",    "SNK-001", 2,  90,  55, 35, 10, "snack"),
            ("Potato Chips 100g",     "SNK-002", 2, 100,  60, 28,  8, "snack"),
            ("Roasted Peanuts",       "SNK-003", 2,  80,  48, 18,  6, "snack"),
            ("Maize Flour 2kg",       "GRC-001", 3, 240, 180, 24,  8, "grocery"),
            ("Cooking Oil 1L",        "GRC-002", 3, 380, 290, 16,  6, "grocery"),
            ("Brown Sugar 1kg",       "GRC-003", 3, 150, 110, 30, 10, "grocery"),
            ("Bath Soap",             "PCR-001", 4, 110,  70, 26,  8, "care"),
            ("Toothpaste 100g",       "PCR-002", 4, 220, 150, 14,  5, "care"),
            ("Dish Detergent 500ml",  "HSE-001", 5, 190, 130, 12,  5, "home"),
            ("Tissue Rolls (4 pack)", "HSE-002", 5, 260, 190, 19,  7, "home"),
            ("A4 Exercise Book",      "STA-001", 6,  70,  40, 40, 12, "stationery"),
            ("Ballpoint Pen (12)",    "STA-002", 6, 240, 170, 15,  6, "stationery"),
            ("USB Flash Drive 16GB",  "ELC-001", 7, 950, 720,  9,  4, "tech"),
            ("Pocket Calculator",     "ELC-002", 7, 650, 480,  7,  4, "tech"),
            ("Bananas (per kg)",      "FRH-001", 8, 120,  80, 22,  8, "fresh"),
            ("Avocados (each)",       "FRH-002", 8,  80,  50, 11,  6, "fresh")
        };

        foreach (var p in products)
        {
            Run(@"INSERT INTO Products(Name, Sku, CategoryId, Price, Cost, StockLevel, ReorderLevel, ImageKey)
                  VALUES(@n, @s, @c, @p, @co, @st, @r, @i)", cmd =>
            {
                cmd.Parameters.AddWithValue("@n", p.name);
                cmd.Parameters.AddWithValue("@s", p.sku);
                cmd.Parameters.AddWithValue("@c", p.category);
                cmd.Parameters.AddWithValue("@p", p.price);
                cmd.Parameters.AddWithValue("@co", p.cost);
                cmd.Parameters.AddWithValue("@st", p.stock);
                cmd.Parameters.AddWithValue("@r", p.reorder);
                cmd.Parameters.AddWithValue("@i", p.icon);
            });
        }

        (string name, string phone, string email)[] customers =
        {
            ("Walk-in Customer", "0000000000", "walkin@nexamart.co.ke"),
            ("Mary Wanjiku",     "0712345678", "mary.wanjiku@example.co.ke"),
            ("Peter Otieno",     "0723456789", "peter.otieno@example.co.ke"),
            ("Grace Akinyi",     "0734567890", "grace.akinyi@example.co.ke"),
            ("John Kamau",       "0745678901", "john.kamau@example.co.ke")
        };
        foreach (var c in customers)
        {
            Run("INSERT INTO Customers(Name, Phone, Email, CreatedAt) VALUES(@n, @p, @e, @d)", cmd =>
            {
                cmd.Parameters.AddWithValue("@n", c.name);
                cmd.Parameters.AddWithValue("@p", c.phone);
                cmd.Parameters.AddWithValue("@e", c.email);
                cmd.Parameters.AddWithValue("@d", DateTime.Today.AddDays(-45).ToString("yyyy-MM-dd"));
            });
        }

        Random random = new Random(2026);
        string[] paymentMethods = { "Cash", "M-Pesa", "Card" };
        for (int saleNumber = 0; saleNumber < 9; saleNumber++)
        {
            DateTime saleDate = DateTime.Today.AddDays(-saleNumber).AddHours(9 + saleNumber % 8);
            int customerId = 1 + saleNumber % 5;
            int itemCount = 2 + saleNumber % 3;
            decimal subtotal = 0;
            List<(int id, string name, decimal price, int qty)> lines = new List<(int, string, decimal, int)>();

            for (int k = 0; k < itemCount; k++)
            {
                int index = random.Next(products.Length);
                int quantity = 1 + random.Next(3);
                decimal price = Convert.ToDecimal(products[index].price);
                lines.Add((index + 1, products[index].name, price, quantity));
                subtotal += price * quantity;
            }

            decimal tax = Math.Round(subtotal * 0.16m, 2);
            decimal total = subtotal + tax;
            string invoice = $"INV-{saleDate:yyyyMMdd}-{(saleNumber + 1):D3}";
            string payment = paymentMethods[saleNumber % paymentMethods.Length];

            long saleId = RunScalar(@"INSERT INTO Sales(InvoiceNo, CustomerId, SaleDate, SubTotal, Tax, Discount, Total, PaymentMethod, Cashier)
                                      VALUES(@inv, @cid, @date, @sub, @tax, 0, @tot, @pay, 'Admin');
                                      SELECT last_insert_rowid();", cmd =>
            {
                cmd.Parameters.AddWithValue("@inv", invoice);
                cmd.Parameters.AddWithValue("@cid", customerId);
                cmd.Parameters.AddWithValue("@date", saleDate.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@sub", subtotal);
                cmd.Parameters.AddWithValue("@tax", tax);
                cmd.Parameters.AddWithValue("@tot", total);
                cmd.Parameters.AddWithValue("@pay", payment);
            });

            foreach (var line in lines)
            {
                Run(@"INSERT INTO SaleItems(SaleId, ProductId, ProductName, UnitPrice, Quantity, LineTotal)
                      VALUES(@sid, @pid, @name, @price, @qty, @total)", cmd =>
                {
                    cmd.Parameters.AddWithValue("@sid", saleId);
                    cmd.Parameters.AddWithValue("@pid", line.id);
                    cmd.Parameters.AddWithValue("@name", line.name);
                    cmd.Parameters.AddWithValue("@price", line.price);
                    cmd.Parameters.AddWithValue("@qty", line.qty);
                    cmd.Parameters.AddWithValue("@total", line.price * line.qty);
                });
                Run("UPDATE Products SET StockLevel = StockLevel - @qty WHERE Id = @id", cmd =>
                {
                    cmd.Parameters.AddWithValue("@qty", line.qty);
                    cmd.Parameters.AddWithValue("@id", line.id);
                });
                Run(@"INSERT INTO StockMovements(ProductId, Change, Reason, Reference, CreatedAt)
                      VALUES(@pid, @change, 'Sale', @ref, @date)", cmd =>
                {
                    cmd.Parameters.AddWithValue("@pid", line.id);
                    cmd.Parameters.AddWithValue("@change", -line.qty);
                    cmd.Parameters.AddWithValue("@ref", invoice);
                    cmd.Parameters.AddWithValue("@date", saleDate.ToString("yyyy-MM-dd HH:mm:ss"));
                });
            }
        }

        transaction.Commit();
    }

    private static object ExecuteOn(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }
}

internal static class IntExtensions
{
    public static int ToInt(this string value) => Convert.ToInt32(value);
}
