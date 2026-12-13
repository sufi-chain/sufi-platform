using System.Reflection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Mongo2Go;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCMS.EntityFrameworkCore;
using SufiChain.SufiPlatform.SufiCMS.MongoDB.Repositories;
using SufiChain.SufiPlatform.SufiCMS.Pages;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCMS;

public class PageEditLockTests
{
    [Fact]
    public async Task Opening_the_editor_lock_does_not_update_the_page_aggregate()
    {
        var userId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var now = new DateTime(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);
        var page = new Page(Guid.NewGuid(), PageKind.Page, "qa-340-test", "en");
        page.AddVariant(Guid.NewGuid(), "en", "QA 340 test");
        page.LastModificationTime.ShouldBeNull();
        page.EditLockUserId.ShouldBeNull();

        var repository = Substitute.For<IPageRepository>();
        repository.FindAsync(page.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(page);
        repository.TryAcquireEditLockAsync(
                page.Id,
                userId,
                now,
                now.AddMinutes(CMSConsts.EditLockMinutes),
                Arg.Any<CancellationToken>())
            .Returns(1);
        var service = new PageAppService(repository, null!, null!, null!, null!, null!, null!, null!)
        {
            LazyServiceProvider = LockServices(userId, now)
        };

        var first = await service.AcquireLockAsync(page.Id);
        var second = await service.AcquireLockAsync(page.Id);

        first.Acquired.ShouldBeTrue();
        second.Acquired.ShouldBeTrue();
        first.LockedByUserId.ShouldBe(userId);
        second.ExpiresAt.ShouldBe(now.AddMinutes(CMSConsts.EditLockMinutes));
        page.EditLockUserId.ShouldBeNull();
        page.LastModificationTime.ShouldBeNull();
        page.LastModifierId.ShouldBeNull();
        await repository.Received(2).TryAcquireEditLockAsync(
            page.Id,
            userId,
            now,
            now.AddMinutes(CMSConsts.EditLockMinutes),
            Arg.Any<CancellationToken>());
        await repository.DidNotReceiveWithAnyArgs().SetEditLockAsync(default, default, default, default);
        await repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default);

        page.AcquireLock(userId, now);
        await service.ReleaseLockAsync(page.Id);

        page.EditLockUserId.ShouldBe(userId);
        await repository.Received(1).TryReleaseEditLockAsync(page.Id, userId, Arg.Any<CancellationToken>());
        await repository.DidNotReceiveWithAnyArgs().SetEditLockAsync(default, default, default, default);
        await repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default);
    }

    [Fact]
    public async Task Lock_columns_change_without_touching_audit_fields()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), "cms-lock-" + Guid.NewGuid().ToString("N") + ".db");
        var options = new DbContextOptionsBuilder<CMSDbContext>().UseSqlite("Data Source=" + databasePath).Options;
        var pageId = Guid.NewGuid();
        var created = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);
        var modified = new DateTime(2026, 11, 2, 9, 30, 0, DateTimeKind.Utc);
        var modifier = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var stamp = "unchanged-stamp";

        await InsertPageAsync(options, pageId, created, modified, modifier, stamp);

        var userId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var expires = new DateTime(2026, 11, 11, 12, 2, 0, DateTimeKind.Utc);
        await using (var writing = new CMSDbContext(options))
        {
            await PageEditLockColumns.ApplyAsync(writing.Set<Page>().IgnoreQueryFilters(), pageId, userId, expires);
        }

        await using var reading = new CMSDbContext(options);
        var stored = await reading.Set<Page>().IgnoreQueryFilters().AsNoTracking().SingleAsync(page => page.Id == pageId);
        stored.EditLockUserId.ShouldBe(userId);
        stored.EditLockExpiresAt.ShouldBe(expires);
        stored.LastModificationTime.ShouldBe(modified);
        stored.LastModifierId.ShouldBe(modifier);
        stored.CreationTime.ShouldBe(created);
        stored.ConcurrencyStamp.ShouldBe(stamp);
        DeleteSqliteFile(databasePath);
    }

    [Fact]
    public async Task A_second_editor_does_not_take_a_live_lock()
    {
        var otherUser = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var now = new DateTime(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);
        var page = new Page(Guid.NewGuid(), PageKind.Page, "qa-340-test", "en");
        var repository = Substitute.For<IPageRepository>();
        repository.FindAsync(page.Id, true, Arg.Any<CancellationToken>()).Returns(page);
        repository.TryAcquireEditLockAsync(
                page.Id,
                otherUser,
                now,
                now.AddMinutes(CMSConsts.EditLockMinutes),
                Arg.Any<CancellationToken>())
            .Returns(0);
        repository.FindAsync(page.Id, false, Arg.Any<CancellationToken>()).Returns(_ =>
        {
            page.AcquireLock(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), now);
            return page;
        });
        var service = new PageAppService(repository, null!, null!, null!, null!, null!, null!, null!)
        {
            LazyServiceProvider = LockServices(otherUser, now)
        };

        var lost = await service.AcquireLockAsync(page.Id);

        lost.Acquired.ShouldBeFalse();
        lost.LockedByUserId.ShouldBe(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        lost.ExpiresAt.ShouldBe(now.AddMinutes(CMSConsts.EditLockMinutes));
        page.LastModificationTime.ShouldBeNull();
        await repository.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default, default);
    }

    [Fact]
    public async Task Only_one_editor_acquires_the_row_lock()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), "cms-lock-race-" + Guid.NewGuid().ToString("N") + ".db");
        var options = new DbContextOptionsBuilder<CMSDbContext>().UseSqlite("Data Source=" + databasePath).Options;
        var pageId = Guid.NewGuid();
        var created = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);
        var modified = new DateTime(2026, 11, 2, 9, 30, 0, DateTimeKind.Utc);
        var modifier = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var firstUser = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var secondUser = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var now = new DateTime(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);
        var firstExpiry = now.AddMinutes(CMSConsts.EditLockMinutes);
        var secondExpiry = firstExpiry.AddMinutes(1);

        try
        {
            await InsertPageAsync(options, pageId, created, modified, modifier, "unchanged-stamp");
            await using (var writing = new CMSDbContext(options))
            {
                var pages = writing.Set<Page>().IgnoreQueryFilters();
                (await PageEditLockColumns.TryAcquireAsync(pages, pageId, firstUser, now, firstExpiry)).ShouldBe(1);
                (await PageEditLockColumns.TryAcquireAsync(pages, pageId, secondUser, now.AddSeconds(1), secondExpiry)).ShouldBe(0);
                (await PageEditLockColumns.TryAcquireAsync(pages, pageId, firstUser, now.AddSeconds(2), secondExpiry)).ShouldBe(1);
            }

            await using var reading = new CMSDbContext(options);
            var stored = await reading.Set<Page>().IgnoreQueryFilters().AsNoTracking().SingleAsync(page => page.Id == pageId);
            stored.EditLockUserId.ShouldBe(firstUser);
            stored.EditLockExpiresAt.ShouldBe(secondExpiry);
            stored.LastModificationTime.ShouldBe(modified);
            stored.LastModifierId.ShouldBe(modifier);
            stored.CreationTime.ShouldBe(created);
            stored.ConcurrencyStamp.ShouldBe("unchanged-stamp");
        }
        finally
        {
            DeleteSqliteFile(databasePath);
        }
    }

    [Fact]
    public async Task Only_one_editor_acquires_the_document_lock()
    {
        try
        {
            BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        }
        catch (BsonSerializationException)
        {
            // The suite already chose a Guid representation. Insert and filter share it.
        }

        using var runner = MongoDbRunner.Start();
        var pages = new MongoClient(runner.ConnectionString).GetDatabase("cms-lock").GetCollection<Page>("Pages");
        var page = new Page(Guid.NewGuid(), PageKind.Page, "qa-340-test", "en");
        var modified = new DateTime(2026, 11, 2, 9, 30, 0, DateTimeKind.Utc);
        var modifier = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        SetAudit(page, modified, modifier);
        await pages.InsertOneAsync(page);

        var firstUser = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var secondUser = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var now = new DateTime(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);
        var firstExpiry = now.AddMinutes(CMSConsts.EditLockMinutes);
        var secondExpiry = firstExpiry.AddMinutes(1);
        var won = await Task.WhenAll(
            PageEditLockDocuments.TryAcquireAsync(pages, page.Id, null, firstUser, now, firstExpiry),
            PageEditLockDocuments.TryAcquireAsync(pages, page.Id, null, secondUser, now, secondExpiry));
        won.Count(count => count == 1).ShouldBe(1);

        var loser = won[0] == 1 ? secondUser : firstUser;
        var winner = won[0] == 1 ? firstUser : secondUser;
        (await PageEditLockDocuments.TryAcquireAsync(pages, page.Id, null, loser, now.AddSeconds(1), secondExpiry)).ShouldBe(0);
        (await PageEditLockDocuments.TryAcquireAsync(pages, page.Id, null, winner, now.AddSeconds(2), secondExpiry)).ShouldBe(1);

        var stored = await pages.Find(item => item.Id == page.Id).SingleAsync();
        stored.EditLockUserId.ShouldBe(winner);
        stored.EditLockExpiresAt.ShouldBe(secondExpiry);
        stored.LastModificationTime.ShouldBe(modified);
        stored.LastModifierId.ShouldBe(modifier);
        stored.ConcurrencyStamp.ShouldBe(page.ConcurrencyStamp);
    }

    [Fact]
    public async Task A_null_or_missing_expiry_does_not_hold_the_document_lock()
    {
        try
        {
            BsonSerializer.RegisterSerializer(new GuidSerializer(GuidRepresentation.Standard));
        }
        catch (BsonSerializationException)
        {
            // The suite already chose a Guid representation. Insert and filter share it.
        }

        using var runner = MongoDbRunner.Start();
        var pages = new MongoClient(runner.ConnectionString).GetDatabase("cms-lock").GetCollection<Page>("Pages");
        var holder = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var next = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var now = new DateTime(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);
        var expiry = now.AddMinutes(CMSConsts.EditLockMinutes);

        var nullExpiry = new Page(Guid.NewGuid(), PageKind.Page, "qa-null-expiry", "en");
        SetLock(nullExpiry, holder, null);
        await pages.InsertOneAsync(nullExpiry);
        (await PageEditLockDocuments.TryAcquireAsync(pages, nullExpiry.Id, null, next, now, expiry)).ShouldBe(1);

        var missing = new Page(Guid.NewGuid(), PageKind.Page, "qa-missing-expiry", "en");
        SetLock(missing, holder, now.AddMinutes(5));
        await pages.InsertOneAsync(missing);
        await pages.UpdateOneAsync(
            Builders<Page>.Filter.Eq(page => page.Id, missing.Id),
            Builders<Page>.Update.Unset(page => page.EditLockExpiresAt));
        (await PageEditLockDocuments.TryAcquireAsync(pages, missing.Id, null, next, now, expiry)).ShouldBe(1);
        (await PageEditLockDocuments.TryReleaseAsync(pages, missing.Id, null, holder)).ShouldBe(0);
        (await PageEditLockDocuments.TryReleaseAsync(pages, missing.Id, null, next)).ShouldBe(1);

        var stored = await pages.Find(item => item.Id == missing.Id).SingleAsync();
        stored.EditLockUserId.ShouldBeNull();
        stored.EditLockExpiresAt.ShouldBeNull();
    }

    [Fact]
    public async Task Release_clears_only_the_holder_and_takeover_replaces_a_live_lock()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), "cms-lock-release-" + Guid.NewGuid().ToString("N") + ".db");
        var options = new DbContextOptionsBuilder<CMSDbContext>().UseSqlite("Data Source=" + databasePath).Options;
        var pageId = Guid.NewGuid();
        var created = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);
        var modified = new DateTime(2026, 11, 2, 9, 30, 0, DateTimeKind.Utc);
        var modifier = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var holder = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var next = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var now = new DateTime(2026, 11, 11, 12, 0, 0, DateTimeKind.Utc);
        var live = now.AddMinutes(CMSConsts.EditLockMinutes);
        var taken = live.AddMinutes(1);

        try
        {
            await InsertPageAsync(options, pageId, created, modified, modifier, "unchanged-stamp");
            await using (var writing = new CMSDbContext(options))
            {
                var pages = writing.Set<Page>().IgnoreQueryFilters();
                (await PageEditLockColumns.TryAcquireAsync(pages, pageId, holder, now, live)).ShouldBe(1);
                (await PageEditLockColumns.TryReleaseAsync(pages, pageId, next)).ShouldBe(0);
                (await PageEditLockColumns.TryTakeOverAsync(pages, pageId, next, taken)).ShouldBe(1);
                (await PageEditLockColumns.TryReleaseAsync(pages, pageId, holder)).ShouldBe(0);
                (await PageEditLockColumns.TryReleaseAsync(pages, pageId, next)).ShouldBe(1);
            }

            await using var reading = new CMSDbContext(options);
            var stored = await reading.Set<Page>().IgnoreQueryFilters().AsNoTracking().SingleAsync(page => page.Id == pageId);
            stored.EditLockUserId.ShouldBeNull();
            stored.EditLockExpiresAt.ShouldBeNull();
            stored.LastModificationTime.ShouldBe(modified);
            stored.LastModifierId.ShouldBe(modifier);
        }
        finally
        {
            DeleteSqliteFile(databasePath);
        }
    }

    private static void DeleteSqliteFile(string databasePath)
    {
        // Windows keeps the SQLite file open until the connection pool releases it.
        SqliteConnection.ClearAllPools();
        File.Delete(databasePath);
    }

    private static async Task InsertPageAsync(
        DbContextOptions<CMSDbContext> options,
        Guid pageId,
        DateTime created,
        DateTime modified,
        Guid modifier,
        string stamp)
    {
        await using var setup = new CMSDbContext(options);
        await setup.Database.EnsureCreatedAsync();
        var entity = setup.Model.FindEntityType(typeof(Page))!;
        var table = entity.GetSchema() is { Length: > 0 } schema
            ? $"\"{schema}\".\"{entity.GetTableName()}\""
            : $"\"{entity.GetTableName()}\"";
        string Column(string property) => entity.FindProperty(property)!.GetColumnName();
        var extra = "'{{}}'";
        // Table and column names come from the EF model. They cannot be query parameters.
#pragma warning disable EF1003
        await setup.Database.ExecuteSqlRawAsync(
            "INSERT INTO " + table +
            " (\"" + Column("Id") + "\", \"" + Column("TenantId") + "\", \"" + Column("Kind") + "\", \"" + Column("Slug") +
            "\", \"" + Column("Status") + "\", \"" + Column("DefaultCulture") + "\", \"" + Column("IsSectionTemplate") +
            "\", \"" + Column("ShowInNavigation") + "\", \"" + Column("ShowBreadcrumb") + "\", \"" + Column("NavigationOrder") + "\", \"" + Column("ExtraProperties") +
            "\", \"" + Column("ConcurrencyStamp") + "\", \"" + Column("CreationTime") + "\", \"" + Column("IsDeleted") +
            "\", \"" + Column("LastModificationTime") + "\", \"" + Column("LastModifierId") + "\") VALUES (" +
            Sql(pageId) + ", NULL, " + (int)PageKind.Page + ", 'qa-340-test', " +
            (int)PageStatus.Draft + ", 'en', 0, 0, 0, 0, " + extra + ", " +
            Sql(stamp) + ", " + Sql(created) + ", 0, " + Sql(modified) + ", " + Sql(modifier) + ")");
#pragma warning restore EF1003
    }

    private static void SetLock(Page page, Guid userId, DateTime? expiresAt)
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        page.GetType().GetProperty(nameof(Page.EditLockUserId), flags)!.SetValue(page, userId);
        page.GetType().GetProperty(nameof(Page.EditLockExpiresAt), flags)!.SetValue(page, expiresAt);
    }

    private static void SetAudit(Page page, DateTime modified, Guid modifier)
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        page.GetType().GetProperty(nameof(Page.LastModificationTime), flags)!.SetValue(page, modified);
        page.GetType().GetProperty(nameof(Page.LastModifierId), flags)!.SetValue(page, modifier);
    }

    private static string Sql(object value)
    {
        return value switch
        {
            Guid id => "'" + id.ToString("D").ToUpperInvariant() + "'",
            DateTime time => "'" + time.ToString("yyyy-MM-dd HH:mm:ss") + "'",
            string text => "'" + text.Replace("'", "''") + "'",
            _ => throw new InvalidOperationException(value.GetType().FullName)
        };
    }

    private static IAbpLazyServiceProvider LockServices(Guid userId, DateTime now)
    {
        var user = Substitute.For<ICurrentUser>();
        user.Id.Returns(userId);
        user.IsAuthenticated.Returns(true);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(now);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<ICurrentUser>().Returns(user);
        lazy.LazyGetRequiredService<IClock>().Returns(clock);
        lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
        return lazy;
    }
}
