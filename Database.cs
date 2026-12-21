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
        TryExecute("INSERT OR IGNORE INTO Settings(Key, Value) VALUES('Locale', 'en-KE');");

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
            Id = Convert.ToInt32(row["Id"]),
            Name = Convert.ToString(row["Name"]) ?? string.Empty,
            Phone = Convert.ToString(row["Phone"]) ?? string.Empty,
            Email = Convert.ToString(row["Email"]) ?? string.Empty,
            CreatedAt = Convert.ToString(row["CreatedAt"]) ?? string.Empty,
            TotalSpend = row.IsNull("TotalSpend") ? 0m : Convert.ToDecimal(row["TotalSpend"])
        }).ToList();
    }

    // MAX on the numeric suffix keeps numbers monotonic if an earlier test row is deleted;
    // COUNT(*) + 1 would reuse a sequence number after such a deletion.
    private const string NextInvoiceSql = @"
        SELECT COALESCE(MAX(CAST(substr(InvoiceNo, length(@prefix) + 1) AS INTEGER)), 0)
        FROM Sales WHERE InvoiceNo LIKE @prefix || '%'";

    public static string NextDisplayInvoice()
    {
        string prefix = "INV-" + DateTime.Today.ToString("yyyyMMdd") + "-";
        long sequence = Convert.ToInt64(Scalar(NextInvoiceSql,
            command => command.Parameters.AddWithValue("@prefix", prefix))) + 1;
        return $"{prefix}{sequence:D3}";
    }

    public static string NextInvoice(SqliteConnection connection, SqliteTransaction transaction)
    {
        string prefix = "INV-" + DateTime.Today.ToString("yyyyMMdd") + "-";
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = NextInvoiceSql;
        command.Parameters.AddWithValue("@prefix", prefix);
        long sequence = Convert.ToInt64(command.ExecuteScalar()) + 1;
        return $"{prefix}{sequence:D3}";
    }


}

internal static class IntExtensions
{
    public static int ToInt(this string value) => Convert.ToInt32(value);
}
