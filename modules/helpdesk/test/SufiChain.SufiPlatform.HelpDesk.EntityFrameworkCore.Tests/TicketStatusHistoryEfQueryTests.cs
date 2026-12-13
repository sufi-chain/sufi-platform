using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public class TicketStatusHistoryEfQueryTests
{
    [Fact]
    public async Task Sqlite_pages_status_history_newest_first_for_one_ticket()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TicketingDbContext>().UseSqlite(connection).Options;
        await using var db = new TicketingDbContext(options);
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF;");

        var ticketId = Guid.NewGuid();
        var other = Guid.NewGuid();
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        await InsertAsync(db, Row(ticketId, start));
        await InsertAsync(db, Row(ticketId, start.AddHours(2)));
        await InsertAsync(db, Row(ticketId, start.AddHours(1)));
        await InsertAsync(db, Row(other, start.AddHours(4)));

        db.LazyServiceProvider = new AbpLazyServiceProvider(new ServiceCollection()
            .AddSingleton<ICurrentTenant>(new HostTenant())
            .AddSingleton<IDataFilter>(new EnabledDataFilter())
            .BuildServiceProvider());
        var page = await TicketStatusHistoryQuery
            .ForTicketNewestFirst(db.TicketStatusHistory, ticketId)
            .Skip(1)
            .Take(1)
            .ToListAsync();

        page.Count.ShouldBe(1);
        page[0].At.ShouldBe(start.AddHours(1));
        page[0].TicketId.ShouldBe(ticketId);
    }

    private static TicketStatusHistory Row(Guid ticketId, DateTime at) =>
        new(Guid.NewGuid(), null, ticketId, Guid.NewGuid(), Guid.NewGuid(), at, Guid.NewGuid());

    private static async Task InsertAsync(TicketingDbContext db, TicketStatusHistory row)
    {
        var entity = db.Model.FindEntityType(typeof(TicketStatusHistory))!;
        var store = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        var names = new List<string>();
        var placeholders = new List<string>();
        var values = new List<object>();
        foreach (var property in entity.GetProperties())
        {
            var column = property.GetColumnName(store);
            if (column == null || property.PropertyInfo == null)
            {
                continue;
            }

            names.Add($"\"{column}\"");
            placeholders.Add("{" + placeholders.Count + "}");
            values.Add(property.PropertyInfo.GetValue(row) ?? DBNull.Value);
        }

        var table = entity.GetSchema() == null
            ? $"\"{entity.GetTableName()}\""
            : $"\"{entity.GetSchema()}\".\"{entity.GetTableName()}\"";
        var parameters = placeholders.Select(item => "@p" + item.Trim('{', '}')).ToList();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = $"INSERT INTO {table} ({string.Join(", ", names)}) VALUES ({string.Join(", ", parameters)})";
        for (var index = 0; index < values.Count; index++)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = "@p" + index;
            parameter.Value = values[index];
            command.Parameters.Add(parameter);
        }

        await command.ExecuteNonQueryAsync();
    }

    private sealed class EnabledDataFilter : IDataFilter
    {
        public IDisposable Enable<TFilter>() where TFilter : class => new Noop();
        public IDisposable Disable<TFilter>() where TFilter : class => new Noop();
        public bool IsEnabled<TFilter>() where TFilter : class => true;
        private sealed class Noop : IDisposable { public void Dispose() { } }
    }

    private sealed class HostTenant : ICurrentTenant
    {
        public bool IsAvailable => false;
        public Guid? Id => null;
        public string? Name => null;
        public IDisposable Change(Guid? id, string? name = null) => new Noop();
        private sealed class Noop : IDisposable { public void Dispose() { } }
    }
}
