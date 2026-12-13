using Microsoft.Data.Sqlite;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing;

public class LegacyTicketStatusColumnCopyTests
{
    [Fact]
    public void Every_legacy_status_maps_to_the_default_workflow_key_and_back()
    {
        foreach (var status in LegacyTicketStatusColumnCopy.Statuses)
        {
            LegacyTicketStatusColumnCopy.KeyFor(status.Value).ShouldBe(status.Key);
            LegacyTicketStatusColumnCopy.ValueFor(status.Key).ShouldBe(status.Value);
            LegacyTicketStatusColumnCopy.CopyToWorkflowStatusSql.ShouldContain($"WHEN {status.Value} THEN N'{status.Key}'");
            LegacyTicketStatusColumnCopy.RestoreStatusSql.ShouldContain($"WHEN N'{status.Key}' THEN {status.Value}");
        }

        LegacyTicketStatusColumnCopy.KeyFor(99).ShouldBe(TicketWorkflowStatusKeys.New);
        LegacyTicketStatusColumnCopy.ValueFor("missing").ShouldBe(0);
        LegacyTicketStatusColumnCopy.CopyToWorkflowStatusSql.ShouldContain("JOIN");
        LegacyTicketStatusColumnCopy.RestoreStatusSql.ShouldContain("JOIN");
    }

    [Fact]
    public void Seeded_rows_match_the_default_service_workflow()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        workflow.Name.ShouldBe(TicketWorkflow.DefaultName);
        workflow.Statuses.Count.ShouldBe(LegacyTicketStatusColumnCopy.Statuses.Length);
        foreach (var seeded in LegacyTicketStatusColumnCopy.Statuses)
        {
            var status = workflow.RequireByKey(seeded.Key);
            status.SortOrder.ShouldBe(seeded.Value);
            status.Color.ShouldBe(seeded.Color);
            status.IsInitial.ShouldBe(seeded.Initial);
            status.IsFinal.ShouldBe(seeded.Final);
            status.IsCancelled.ShouldBe(seeded.Cancelled);
            status.PausesSla.ShouldBe(seeded.Pauses);
            status.StopsSla.ShouldBe(seeded.Stops);
            LegacyTicketStatusColumnCopy.EnsureDefaultWorkflowSql.ShouldContain(seeded.Key);
        }

        workflow.Transitions.Count.ShouldBe(LegacyTicketStatusColumnCopy.Transitions.Length);
        foreach (var link in LegacyTicketStatusColumnCopy.Transitions)
        {
            var from = workflow.RequireByKey(link.FromKey);
            var to = workflow.RequireByKey(link.ToKey);
            workflow.Transitions.ShouldContain(transition =>
                transition.FromStatusId == from.Id &&
                transition.ToStatusId == to.Id &&
                transition.Name == link.Name);
            LegacyTicketStatusColumnCopy.EnsureDefaultWorkflowSql.ShouldContain(link.Name);
        }
    }

    [Fact]
    public void Copy_uses_the_tenant_template_and_down_restores_the_old_status()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        Execute(connection, $"""
            CREATE TABLE "{LegacyTicketStatusColumnCopy.WorkflowsTable}" (
                "Id" TEXT NOT NULL PRIMARY KEY,
                "TenantId" TEXT NULL,
                "ProjectId" TEXT NULL,
                "Name" TEXT NOT NULL,
                "IsDefault" INTEGER NOT NULL,
                "IsDeleted" INTEGER NOT NULL
            );
            CREATE TABLE "{LegacyTicketStatusColumnCopy.StatusesTable}" (
                "Id" TEXT NOT NULL PRIMARY KEY,
                "WorkflowId" TEXT NOT NULL,
                "Key" TEXT NOT NULL,
                "IsDeleted" INTEGER NOT NULL
            );
            CREATE TABLE "{LegacyTicketStatusColumnCopy.TicketsTable}" (
                "Id" TEXT NOT NULL PRIMARY KEY,
                "TenantId" TEXT NULL,
                "Status" INTEGER NOT NULL,
                "WorkflowStatusId" TEXT NOT NULL
            );
            """);

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var templateA = SeedWorkflow(connection, tenantA, projectId: null);
        var templateB = SeedWorkflow(connection, tenantB, projectId: null);
        var host = SeedWorkflow(connection, tenantId: null, projectId: null);
        var projectWorkflow = SeedWorkflow(connection, tenantA, projectId: Guid.NewGuid());

        var empty = Guid.Empty.ToString("D");
        var tickets = new List<(Guid Id, Guid? TenantId, int Status)>();
        foreach (var status in LegacyTicketStatusColumnCopy.Statuses)
        {
            tickets.Add((Guid.NewGuid(), tenantA, status.Value));
            tickets.Add((Guid.NewGuid(), null, status.Value));
        }

        tickets.Add((Guid.NewGuid(), tenantB, 6));
        var unknown = Guid.NewGuid();
        tickets.Add((unknown, tenantA, 99));
        var unmatchedTenant = Guid.NewGuid();
        var orphan = Guid.NewGuid();
        tickets.Add((orphan, unmatchedTenant, 2));

        foreach (var ticket in tickets)
        {
            Execute(connection, $"""
                INSERT INTO "{LegacyTicketStatusColumnCopy.TicketsTable}"
                    ("Id", "TenantId", "Status", "WorkflowStatusId")
                VALUES ('{ticket.Id:D}', {SqlGuid(ticket.TenantId)}, {ticket.Status}, '{empty}');
                """);
        }

        Execute(connection, LegacyTicketStatusColumnCopy.CopyToWorkflowStatusSqliteSql);

        foreach (var ticket in tickets.Where(item => item.Id != orphan))
        {
            var expected = ticket.TenantId == tenantA
                ? templateA[LegacyTicketStatusColumnCopy.KeyFor(ticket.Status)]
                : ticket.TenantId == tenantB
                    ? templateB[LegacyTicketStatusColumnCopy.KeyFor(ticket.Status)]
                    : host[LegacyTicketStatusColumnCopy.KeyFor(ticket.Status)];
            StatusId(connection, ticket.Id).ShouldBe(expected.ToString("D"));
            StatusId(connection, ticket.Id).ShouldNotBe(projectWorkflow[LegacyTicketStatusColumnCopy.KeyFor(ticket.Status)].ToString("D"));
        }

        StatusId(connection, unknown).ShouldBe(templateA[TicketWorkflowStatusKeys.New].ToString("D"));
        StatusId(connection, orphan).ShouldBe(empty);

        Execute(connection, LegacyTicketStatusColumnCopy.RestoreStatusSqliteSql);
        foreach (var ticket in tickets.Where(item => item.Id != orphan))
        {
            StatusValue(connection, ticket.Id).ShouldBe(ticket.Status == 99 ? 0 : ticket.Status);
        }

        StatusValue(connection, orphan).ShouldBe(2);
    }

    [Fact]
    public void Migration_copies_status_before_the_column_drop_and_restores_it_on_the_way_down()
    {
        var source = File.ReadAllText(FindMigration());
        var up = source[source.IndexOf("void Up", StringComparison.Ordinal)..source.IndexOf("void Down", StringComparison.Ordinal)];
        var down = source[source.IndexOf("void Down", StringComparison.Ordinal)..];
        var copy = up.IndexOf("CopyToWorkflowStatusSql", StringComparison.Ordinal);
        var drop = up.LastIndexOf("DropColumn", StringComparison.Ordinal);
        copy.ShouldBeGreaterThan(0);
        drop.ShouldBeGreaterThan(copy);
        up.IndexOf("EnsureDefaultWorkflowSql", StringComparison.Ordinal).ShouldBeLessThan(copy);

        var restore = down.IndexOf("RestoreStatusSql", StringComparison.Ordinal);
        var dropStatuses = down.IndexOf("TicketWorkflowStatuses", StringComparison.Ordinal);
        restore.ShouldBeGreaterThan(0);
        dropStatuses.ShouldBeGreaterThan(restore);
    }

    private static Dictionary<string, Guid> SeedWorkflow(SqliteConnection connection, Guid? tenantId, Guid? projectId)
    {
        var workflowId = Guid.NewGuid();
        Execute(connection, $"""
            INSERT INTO "{LegacyTicketStatusColumnCopy.WorkflowsTable}"
                ("Id", "TenantId", "ProjectId", "Name", "IsDefault", "IsDeleted")
            VALUES ('{workflowId:D}', {SqlGuid(tenantId)}, {SqlGuid(projectId)}, '{TicketWorkflow.DefaultName}', 1, 0);
            """);
        var ids = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var status in LegacyTicketStatusColumnCopy.Statuses)
        {
            var id = Guid.NewGuid();
            ids[status.Key] = id;
            Execute(connection, $"""
                INSERT INTO "{LegacyTicketStatusColumnCopy.StatusesTable}"
                    ("Id", "WorkflowId", "Key", "IsDeleted")
                VALUES ('{id:D}', '{workflowId:D}', '{status.Key}', 0);
                """);
        }

        return ids;
    }

    private static string StatusId(SqliteConnection connection, Guid ticketId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT "WorkflowStatusId" FROM "{LegacyTicketStatusColumnCopy.TicketsTable}" WHERE "Id" = '{ticketId:D}';
            """;
        return (string)command.ExecuteScalar()!;
    }

    private static int StatusValue(SqliteConnection connection, Guid ticketId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT "Status" FROM "{LegacyTicketStatusColumnCopy.TicketsTable}" WHERE "Id" = '{ticketId:D}';
            """;
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static string SqlGuid(Guid? value) => value.HasValue ? $"'{value.Value:D}'" : "NULL";

    private static void Execute(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static string FindMigration()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "hosts",
                "SufiChane.SufiPlatform",
                "src",
                "SufiChane.SufiPlatform.EntityFrameworkCore",
                "Migrations",
                "HelpDesk",
                "20261203132213_HelpDeskBoardV13_0a.cs");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("HelpDeskBoardV13_0a migration");
    }
}
