using System.Text;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;

/// <summary>
/// Copies the retired <c>Tickets.Status</c> int into <c>WorkflowStatusId</c> before that column is dropped.
/// The data seeder runs after migrations, so this statement also inserts the default service workflow
/// for each tenant that already has tickets. The seeder then finds that template and leaves it in place.
/// </summary>
public static class LegacyTicketStatusColumnCopy
{
    public const string TicketsTable = "SufiHelpDesk.Ticketing.Tickets";
    public const string WorkflowsTable = "SufiHelpDesk.Ticketing.TicketWorkflows";
    public const string StatusesTable = "SufiHelpDesk.Ticketing.TicketWorkflowStatuses";
    public const string TransitionsTable = "SufiHelpDesk.Ticketing.TicketWorkflowTransitions";

    public static readonly (int Value, string Key, string Color, bool Initial, bool Final, bool Cancelled, bool Pauses, bool Stops)[] Statuses =
    [
        (0, TicketWorkflowStatusKeys.New, "#2563eb", true, false, false, false, false),
        (1, TicketWorkflowStatusKeys.Assigned, "#1d4ed8", false, false, false, false, false),
        (2, TicketWorkflowStatusKeys.InProgress, "#7c3aed", false, false, false, false, false),
        (3, TicketWorkflowStatusKeys.WaitingCustomer, "#d97706", false, false, false, true, false),
        (4, TicketWorkflowStatusKeys.WaitingThirdParty, "#b45309", false, false, false, true, false),
        (5, TicketWorkflowStatusKeys.Resolved, "#16a34a", false, false, false, false, true),
        (6, TicketWorkflowStatusKeys.Closed, "#64748b", false, true, false, false, true),
        (7, TicketWorkflowStatusKeys.Cancelled, "#dc2626", false, true, true, false, false)
    ];

    public static readonly (string FromKey, string ToKey, string Name)[] Transitions =
    [
        (TicketWorkflowStatusKeys.New, TicketWorkflowStatusKeys.Assigned, "Assign"),
        (TicketWorkflowStatusKeys.Assigned, TicketWorkflowStatusKeys.InProgress, "Start"),
        (TicketWorkflowStatusKeys.InProgress, TicketWorkflowStatusKeys.WaitingCustomer, "WaitForCustomer"),
        (TicketWorkflowStatusKeys.InProgress, TicketWorkflowStatusKeys.WaitingThirdParty, "WaitForThirdParty"),
        (TicketWorkflowStatusKeys.WaitingCustomer, TicketWorkflowStatusKeys.InProgress, "Resume"),
        (TicketWorkflowStatusKeys.WaitingThirdParty, TicketWorkflowStatusKeys.InProgress, "Resume"),
        (TicketWorkflowStatusKeys.InProgress, TicketWorkflowStatusKeys.Resolved, "Resolve"),
        (TicketWorkflowStatusKeys.WaitingCustomer, TicketWorkflowStatusKeys.Resolved, "Resolve"),
        (TicketWorkflowStatusKeys.WaitingThirdParty, TicketWorkflowStatusKeys.Resolved, "Resolve"),
        (TicketWorkflowStatusKeys.Resolved, TicketWorkflowStatusKeys.InProgress, "Reopen"),
        (TicketWorkflowStatusKeys.Resolved, TicketWorkflowStatusKeys.Closed, "Close"),
        (TicketWorkflowStatusKeys.New, TicketWorkflowStatusKeys.Cancelled, "Cancel"),
        (TicketWorkflowStatusKeys.Assigned, TicketWorkflowStatusKeys.Cancelled, "Cancel"),
        (TicketWorkflowStatusKeys.InProgress, TicketWorkflowStatusKeys.Cancelled, "Cancel"),
        (TicketWorkflowStatusKeys.WaitingCustomer, TicketWorkflowStatusKeys.Cancelled, "Cancel"),
        (TicketWorkflowStatusKeys.WaitingThirdParty, TicketWorkflowStatusKeys.Cancelled, "Cancel"),
        (TicketWorkflowStatusKeys.Resolved, TicketWorkflowStatusKeys.Cancelled, "Cancel")
    ];

    public static readonly string EnsureDefaultWorkflowSql = BuildEnsureSql();
    public static readonly string CopyToWorkflowStatusSql = BuildCopySql(sqlite: false);
    public static readonly string RestoreStatusSql = BuildRestoreSql(sqlite: false);
    public static readonly string CopyToWorkflowStatusSqliteSql = BuildCopySql(sqlite: true);
    public static readonly string RestoreStatusSqliteSql = BuildRestoreSql(sqlite: true);

    public static string KeyFor(int status) =>
        Statuses.FirstOrDefault(item => item.Value == status).Key ?? TicketWorkflowStatusKeys.New;

    public static int ValueFor(string key)
    {
        foreach (var status in Statuses)
        {
            if (string.Equals(status.Key, key, StringComparison.Ordinal))
            {
                return status.Value;
            }
        }

        return 0;
    }

    private static string BuildEnsureSql()
    {
        var sql = new StringBuilder();
        var name = Quote(TicketWorkflow.DefaultName);
        sql.AppendLine(
            "INSERT INTO " + Q(WorkflowsTable) +
            " (\"Id\", \"TenantId\", \"ProjectId\", \"Name\", \"IsDefault\", \"ExtraProperties\", \"ConcurrencyStamp\", \"CreationTime\", \"IsDeleted\")");
        sql.AppendLine("SELECT NEWID(), tenants.\"TenantId\", NULL, " + name + ", CAST(1 AS bit), N'{}', CONVERT(nvarchar(40), NEWID()), SYSUTCDATETIME(), CAST(0 AS bit)");
        sql.AppendLine("FROM (SELECT DISTINCT \"TenantId\" FROM " + Q(TicketsTable) + ") AS tenants");
        sql.AppendLine("WHERE NOT EXISTS (");
        sql.AppendLine("    SELECT 1 FROM " + Q(WorkflowsTable) + " AS existing");
        sql.AppendLine("    WHERE existing.\"IsDeleted\" = 0 AND existing.\"IsDefault\" = 1 AND existing.\"ProjectId\" IS NULL AND existing.\"Name\" = " + name);
        sql.AppendLine("      AND ((tenants.\"TenantId\" IS NULL AND existing.\"TenantId\" IS NULL) OR tenants.\"TenantId\" = existing.\"TenantId\")");
        sql.AppendLine(");");

        sql.AppendLine(
            "INSERT INTO " + Q(StatusesTable) +
            " (\"Id\", \"TenantId\", \"WorkflowId\", \"Key\", \"NameLocalizationKey\", \"Color\", \"SortOrder\", \"IsInitial\", \"IsFinal\", \"IsCancelled\", \"PausesSla\", \"StopsSla\", \"ShowOnPortal\", \"CreationTime\", \"IsDeleted\")");
        sql.AppendLine("SELECT NEWID(), w.\"TenantId\", w.\"Id\", v.\"Key\", v.\"LocalizationKey\", v.\"Color\", v.\"SortOrder\", v.\"IsInitial\", v.\"IsFinal\", v.\"IsCancelled\", v.\"PausesSla\", v.\"StopsSla\", CAST(1 AS bit), SYSUTCDATETIME(), CAST(0 AS bit)");
        sql.AppendLine("FROM " + Q(WorkflowsTable) + " AS w");
        sql.AppendLine("INNER JOIN (VALUES");
        for (var i = 0; i < Statuses.Length; i++)
        {
            var status = Statuses[i];
            sql.Append("    (");
            sql.Append(Quote(status.Key));
            sql.Append(", ");
            sql.Append(Quote(TicketWorkflowStatusKeys.LocalizationKey(status.Key)));
            sql.Append(", ");
            sql.Append(Quote(status.Color));
            sql.Append(", ");
            sql.Append(status.Value);
            sql.Append(", ");
            sql.Append(Bit(status.Initial));
            sql.Append(", ");
            sql.Append(Bit(status.Final));
            sql.Append(", ");
            sql.Append(Bit(status.Cancelled));
            sql.Append(", ");
            sql.Append(Bit(status.Pauses));
            sql.Append(", ");
            sql.Append(Bit(status.Stops));
            sql.Append(')');
            sql.AppendLine(i == Statuses.Length - 1 ? "" : ",");
        }

        sql.AppendLine(") AS v(\"Key\", \"LocalizationKey\", \"Color\", \"SortOrder\", \"IsInitial\", \"IsFinal\", \"IsCancelled\", \"PausesSla\", \"StopsSla\") ON 1 = 1");
        sql.AppendLine("WHERE w.\"IsDeleted\" = 0 AND w.\"IsDefault\" = 1 AND w.\"ProjectId\" IS NULL AND w.\"Name\" = " + name);
        sql.AppendLine("  AND NOT EXISTS (");
        sql.AppendLine("    SELECT 1 FROM " + Q(StatusesTable) + " AS s");
        sql.AppendLine("    WHERE s.\"WorkflowId\" = w.\"Id\" AND s.\"Key\" = v.\"Key\" AND s.\"IsDeleted\" = 0");
        sql.AppendLine(");");

        sql.AppendLine(
            "INSERT INTO " + Q(TransitionsTable) +
            " (\"Id\", \"TenantId\", \"WorkflowId\", \"FromStatusId\", \"ToStatusId\", \"Name\", \"CreationTime\", \"IsDeleted\")");
        sql.AppendLine("SELECT NEWID(), w.\"TenantId\", w.\"Id\", src.\"Id\", dst.\"Id\", link.\"Name\", SYSUTCDATETIME(), CAST(0 AS bit)");
        sql.AppendLine("FROM " + Q(WorkflowsTable) + " AS w");
        sql.AppendLine("INNER JOIN (VALUES");
        for (var i = 0; i < Transitions.Length; i++)
        {
            var link = Transitions[i];
            sql.Append("    (");
            sql.Append(Quote(link.FromKey));
            sql.Append(", ");
            sql.Append(Quote(link.ToKey));
            sql.Append(", ");
            sql.Append(Quote(link.Name));
            sql.Append(')');
            sql.AppendLine(i == Transitions.Length - 1 ? "" : ",");
        }

        sql.AppendLine(") AS link(\"FromKey\", \"ToKey\", \"Name\") ON 1 = 1");
        sql.AppendLine("INNER JOIN " + Q(StatusesTable) + " AS src ON src.\"WorkflowId\" = w.\"Id\" AND src.\"Key\" = link.\"FromKey\" AND src.\"IsDeleted\" = 0");
        sql.AppendLine("INNER JOIN " + Q(StatusesTable) + " AS dst ON dst.\"WorkflowId\" = w.\"Id\" AND dst.\"Key\" = link.\"ToKey\" AND dst.\"IsDeleted\" = 0");
        sql.AppendLine("WHERE w.\"IsDeleted\" = 0 AND w.\"IsDefault\" = 1 AND w.\"ProjectId\" IS NULL AND w.\"Name\" = " + name);
        sql.AppendLine("  AND NOT EXISTS (");
        sql.AppendLine("    SELECT 1 FROM " + Q(TransitionsTable) + " AS existing");
        sql.AppendLine("    WHERE existing.\"WorkflowId\" = w.\"Id\" AND existing.\"IsDeleted\" = 0");
        sql.AppendLine("      AND existing.\"FromStatusId\" = src.\"Id\" AND existing.\"ToStatusId\" = dst.\"Id\"");
        sql.AppendLine(");");
        return sql.ToString();
    }

    private static string BuildCopySql(bool sqlite)
    {
        var name = sqlite ? "'" + TicketWorkflow.DefaultName.Replace("'", "''") + "'" : Quote(TicketWorkflow.DefaultName);
        var sql = new StringBuilder();
        sql.AppendLine("UPDATE " + (sqlite ? Q(TicketsTable) + " AS \"t\"" : "\"t\""));
        sql.AppendLine("SET \"WorkflowStatusId\" = \"s\".\"Id\"");
        sql.AppendLine("FROM " + (sqlite ? Q(WorkflowsTable) + " AS \"w\"" : Q(TicketsTable) + " AS \"t\""));
        if (!sqlite)
        {
            sql.AppendLine("INNER JOIN " + Q(WorkflowsTable) + " AS \"w\"");
            sql.AppendLine("    ON \"w\".\"IsDefault\" = 1 AND \"w\".\"ProjectId\" IS NULL AND \"w\".\"IsDeleted\" = 0 AND \"w\".\"Name\" = " + name);
            sql.AppendLine("   AND ((\"t\".\"TenantId\" IS NULL AND \"w\".\"TenantId\" IS NULL) OR \"t\".\"TenantId\" = \"w\".\"TenantId\")");
            sql.AppendLine("INNER JOIN " + Q(StatusesTable) + " AS \"s\"");
            sql.AppendLine("    ON \"s\".\"WorkflowId\" = \"w\".\"Id\" AND \"s\".\"IsDeleted\" = 0 AND \"s\".\"Key\" = " + Case("\"t\".\"Status\"", sqlite: false));
        }
        else
        {
            sql.AppendLine("INNER JOIN " + Q(StatusesTable) + " AS \"s\"");
            sql.AppendLine("    ON \"s\".\"WorkflowId\" = \"w\".\"Id\" AND \"s\".\"IsDeleted\" = 0");
            sql.AppendLine("WHERE \"w\".\"IsDefault\" = 1 AND \"w\".\"ProjectId\" IS NULL AND \"w\".\"IsDeleted\" = 0 AND \"w\".\"Name\" = " + name);
            sql.AppendLine("  AND \"s\".\"Key\" = " + Case("\"t\".\"Status\"", sqlite: true));
            sql.AppendLine("  AND ((\"t\".\"TenantId\" IS NULL AND \"w\".\"TenantId\" IS NULL) OR \"t\".\"TenantId\" = \"w\".\"TenantId\");");
        }

        if (!sqlite)
        {
            sql.Append(';');
        }

        return sql.ToString();
    }

    private static string BuildRestoreSql(bool sqlite)
    {
        var sql = new StringBuilder();
        sql.AppendLine("UPDATE " + (sqlite ? Q(TicketsTable) + " AS \"t\"" : "\"t\""));
        sql.AppendLine("SET \"Status\" = " + ReverseCase("\"s\".\"Key\"", sqlite));
        sql.AppendLine("FROM " + (sqlite ? Q(StatusesTable) + " AS \"s\"" : Q(TicketsTable) + " AS \"t\""));
        if (sqlite)
        {
            sql.AppendLine("WHERE \"s\".\"Id\" = \"t\".\"WorkflowStatusId\";");
        }
        else
        {
            sql.AppendLine("INNER JOIN " + Q(StatusesTable) + " AS \"s\" ON \"s\".\"Id\" = \"t\".\"WorkflowStatusId\";");
        }

        return sql.ToString();
    }

    private static string Case(string statusColumn, bool sqlite)
    {
        var sql = new StringBuilder("CASE ");
        sql.Append(statusColumn);
        foreach (var status in Statuses)
        {
            sql.Append(" WHEN ");
            sql.Append(status.Value);
            sql.Append(" THEN ");
            sql.Append(sqlite ? "'" + status.Key + "'" : Quote(status.Key));
        }

        sql.Append(" ELSE ");
        sql.Append(sqlite ? "'" + TicketWorkflowStatusKeys.New + "'" : Quote(TicketWorkflowStatusKeys.New));
        sql.Append(" END");
        return sql.ToString();
    }

    private static string ReverseCase(string keyColumn, bool sqlite)
    {
        var sql = new StringBuilder("CASE ");
        sql.Append(keyColumn);
        foreach (var status in Statuses)
        {
            sql.Append(" WHEN ");
            sql.Append(sqlite ? "'" + status.Key + "'" : Quote(status.Key));
            sql.Append(" THEN ");
            sql.Append(status.Value);
        }

        sql.Append(" ELSE 0 END");
        return sql.ToString();
    }

    private static string Q(string table) => "\"" + table + "\"";

    private static string Quote(string value) => "N'" + value.Replace("'", "''") + "'";

    private static string Bit(bool value) => value ? "CAST(1 AS bit)" : "CAST(0 AS bit)";
}
