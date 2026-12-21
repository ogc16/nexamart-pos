using System;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public static class AuditService
{
    /// <summary>
    /// Non-transactional audit write. Used by settings and other isolated actions.
    /// Failures are swallowed so the caller is never blocked by audit logging.
    /// </summary>
    public static void Log(string entity, string entityId, string action, string actor, string reason = "", string beforeJson = "", string afterJson = "", int registerId = 1)
    {
        try
        {
            using SqliteConnection connection = Database.Open();
            using SqliteCommand command = BuildCommand(connection, null, entity, entityId, action, actor, reason, beforeJson, afterJson, registerId);
            command.ExecuteNonQuery();
        }
        catch
        {
            // Audit logging should not block this non-transactional caller.
        }
    }

    /// <summary>
    /// Transactional audit write. The audit row is written with the same
    /// connection/transaction as the business data, so a failed audit rolls the
    /// whole operation back. This overload intentionally does not swallow errors.
    /// </summary>
    public static void Log(SqliteConnection connection, SqliteTransaction transaction, string entity, string entityId, string action, string actor, string reason = "", string beforeJson = "", string afterJson = "", int registerId = 1)
    {
        if (connection == null) throw new ArgumentNullException(nameof(connection));

        using SqliteCommand command = BuildCommand(connection, transaction, entity, entityId, action, actor, reason, beforeJson, afterJson, registerId);
        command.ExecuteNonQuery();
    }

    private static SqliteCommand BuildCommand(SqliteConnection connection, SqliteTransaction transaction, string entity, string entityId, string action, string actor, string reason, string beforeJson, string afterJson, int registerId)
    {
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"INSERT INTO AuditLog(Entity, EntityId, Action, Actor, RegisterId, BeforeJson, AfterJson, Reason, CreatedAt)
                                 VALUES(@entity, @entityId, @action, @actor, @register, @before, @after, @reason, @created)";
        command.Parameters.AddWithValue("@entity", entity ?? string.Empty);
        command.Parameters.AddWithValue("@entityId", entityId ?? string.Empty);
        command.Parameters.AddWithValue("@action", action ?? string.Empty);
        command.Parameters.AddWithValue("@actor", string.IsNullOrWhiteSpace(actor) ? AppSession.CashierName : actor);
        command.Parameters.AddWithValue("@register", registerId);
        command.Parameters.AddWithValue("@before", beforeJson ?? string.Empty);
        command.Parameters.AddWithValue("@after", afterJson ?? string.Empty);
        command.Parameters.AddWithValue("@reason", reason ?? string.Empty);
        command.Parameters.AddWithValue("@created", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        return command;
    }
}
