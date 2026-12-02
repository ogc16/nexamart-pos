namespace NexaMartPOS;

/// <summary>
/// The cashier signed in at this terminal. The Admin account is the only one
/// allowed to sell beyond available stock, and every override is audited.
/// </summary>
public static class AppSession
{
    public static string CashierName { get; set; } = "Admin";

    public static bool IsAdmin { get; set; } = true;
}
