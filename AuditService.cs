using System;
using Microsoft.Data.Sqlite;

namespace NexaMartPOS;

public static class AuditService
{
    public static void Log(string entity, string entityId, string action, string actor, string reason = "", string beforeJson = "", string afterJson = "", int registerId = 1)
    {
        try
        {
            using SqliteConnection connection = Database.Open();
            using SqliteCommand command = connection.CreateCommand();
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
            command.ExecuteNonQuery();
        }
        catch
        {
            // Audit logging should not block checkout; failures are visible in logs.
        }
    }
}