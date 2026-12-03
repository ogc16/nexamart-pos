using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace NexaMartPOS;

/// <summary>
/// Local PIN authentication. PINs are stored as salted SHA-256 hashes; no
/// plaintext PIN or card data is ever written to the database.
/// </summary>
public static class AuthService
{
    public static void EnsureSeedUsers()
    {
        object count = Database.Scalar("SELECT COUNT(*) FROM Users");
        if (count != null && Convert.ToInt64(count) > 0) return;

        CreateUser("admin", "Admin", "1234", "Admin");
        CreateUser("cashier", "Cashier", "1111", "Cashier");
    }

    public static long CreateUser(string username, string displayName, string pin, string role)
    {
        username = (username ?? string.Empty).Trim();
        if (username.Length == 0) throw new ArgumentException("Username is required.", nameof(username));
        if (string.IsNullOrEmpty(pin)) throw new ArgumentException("PIN is required.", nameof(pin));

        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        Database.Execute(@"INSERT INTO Users(Username, DisplayName, PinHash, Role, IsActive, LastLoginAt, CreatedAt)
                           VALUES(@username, @display, @hash, @role, 1, '', @created)", command =>
        {
            command.Parameters.AddWithValue("@username", username);
            command.Parameters.AddWithValue("@display", string.IsNullOrWhiteSpace(displayName) ? username : displayName.Trim());
            command.Parameters.AddWithValue("@hash", HashPin(username, pin));
            command.Parameters.AddWithValue("@role", string.IsNullOrWhiteSpace(role) ? "Cashier" : role.Trim());
            command.Parameters.AddWithValue("@created", now);
        });

        return Convert.ToInt64(Database.Scalar("SELECT Id FROM Users WHERE Username=@username",
            command => command.Parameters.AddWithValue("@username", username)));
    }

    public static UserAccount Authenticate(string username, string pin)
    {
        username = (username ?? string.Empty).Trim();
        if (username.Length == 0 || string.IsNullOrEmpty(pin)) return null;

        DataTable table = Database.Query(
            "SELECT Id, Username, DisplayName, Role, IsActive, LastLoginAt, PinHash FROM Users WHERE Username=@username AND IsActive=1 LIMIT 1",
            command => command.Parameters.AddWithValue("@username", username));
        if (table.Rows.Count == 0) return null;

        DataRow row = table.Rows[0];
        string expected = Convert.ToString(row["PinHash"]) ?? string.Empty;
        string actual = HashPin(username, pin);
        if (!FixedTimeEquals(expected, actual)) return null;

        string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        long id = Convert.ToInt64(row["Id"]);
        Database.Execute("UPDATE Users SET LastLoginAt=@now WHERE Id=@id", command =>
        {
            command.Parameters.AddWithValue("@now", now);
            command.Parameters.AddWithValue("@id", id);
        });

        return new UserAccount
        {
            Id = (int)id,
            Username = Convert.ToString(row["Username"]) ?? username,
            DisplayName = Convert.ToString(row["DisplayName"]) ?? username,
            Role = Convert.ToString(row["Role"]) ?? "Cashier",
            IsActive = Convert.ToInt32(row["IsActive"]) == 1,
            LastLoginAt = DateTime.TryParse(Convert.ToString(row["LastLoginAt"]), out DateTime last) ? last : (DateTime?)null
        };
    }

    public static string HashPin(string username, string pin)
    {
        string material = (username ?? string.Empty).Trim().ToLowerInvariant() + ":" + (pin ?? string.Empty);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(material));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        byte[] a = Encoding.UTF8.GetBytes(left ?? string.Empty);
        byte[] b = Encoding.UTF8.GetBytes(right ?? string.Empty);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}
