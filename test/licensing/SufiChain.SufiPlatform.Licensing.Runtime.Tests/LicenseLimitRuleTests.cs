using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.Licensing;

public sealed class LicenseLimitRuleTests
{
    [Fact]
    public void Storage_near_starts_at_eighty_percent_and_stops_once_the_cap_is_passed()
    {
        LicenseDatabaseSize.IsNear(79, 100).ShouldBeFalse();
        LicenseDatabaseSize.IsNear(80, 100).ShouldBeTrue();
        LicenseDatabaseSize.IsNear(100, 100).ShouldBeTrue();
        LicenseDatabaseSize.IsNear(101, 100).ShouldBeFalse();
        LicenseDatabaseSize.IsOver(100, 100).ShouldBeFalse();
        LicenseDatabaseSize.IsOver(101, 100).ShouldBeTrue();
        LicenseDatabaseSize.IsNear(1, 0).ShouldBeFalse();
    }

    [Fact]
    public void Provider_detection_accepts_sql_server_and_mongo_and_skips_other_engines()
    {
        LicenseDatabaseSize.Detect(null, "Server=(localdb)\\MSSQLLocalDB;Database=SufiPlatform;Trusted_Connection=True")
            .ShouldBe(LicenseDatabaseKind.SqlServer);
        LicenseDatabaseSize.Detect("SqlServer", "Server=127.0.0.1;Database=SufiPlatform")
            .ShouldBe(LicenseDatabaseKind.SqlServer);
        LicenseDatabaseSize.Detect(null, "mongodb://localhost:27017/tenant_a")
            .ShouldBe(LicenseDatabaseKind.Mongo);
        LicenseDatabaseSize.Detect("PostgreSQL", "Host=localhost;Username=app;Database=SufiPlatform")
            .ShouldBe(LicenseDatabaseKind.Other);
        LicenseDatabaseSize.Detect(null, null).ShouldBe(LicenseDatabaseKind.Unknown);
    }

    [Fact]
    public void Sql_scalar_and_mongo_stats_ignore_unreadable_values()
    {
        LicenseDatabaseSize.ReadSqlScalar(8192).ShouldBe(8192);
        LicenseDatabaseSize.ReadSqlScalar(DBNull.Value).ShouldBeNull();
        LicenseDatabaseSize.ReadMongoStats(storageSize: 10, dataSize: 4).ShouldBe(10);
        LicenseDatabaseSize.ReadMongoStats(storageSize: null, dataSize: 4).ShouldBe(4);
        LicenseDatabaseSize.ReadMongoStats(storageSize: -1, dataSize: null).ShouldBeNull();
        LicenseDatabaseSize.SqlServerUsedBytesSql.ShouldContain("sys.database_files");
        LicenseDatabaseSize.SqlServerUsedBytesSql.ShouldContain("8192");
    }

    [Fact]
    public void Measured_size_is_cached_until_the_window_ends()
    {
        var cache = new LicenseDatabaseSizeCache();
        var at = DateTimeOffset.Parse("2026-12-03T12:00:00Z");
        cache.Set("host", 42, at);

        cache.TryGet("host", at.AddMinutes(9), out var fresh).ShouldBeTrue();
        fresh.ShouldBe(42);
        cache.TryGet("host", at.AddMinutes(10), out _).ShouldBeFalse();
        cache.TryGet("other", at, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("IdentityUserAppService", "CreateAsync", true, LicenseSeatCheck.Take)]
    [InlineData("IdentityUserAppService", "CreateAsync", false, LicenseSeatCheck.None)]
    [InlineData("IdentityUserAppService", "UpdateAsync", true, LicenseSeatCheck.Activate)]
    [InlineData("IdentityUserAppService", "UpdateAsync", false, LicenseSeatCheck.None)]
    [InlineData("OrderAppService", "CreateAsync", true, LicenseSeatCheck.None)]
    public void Seat_check_covers_create_and_activate(string service, string method, bool active, LicenseSeatCheck expected)
    {
        LicenseUserAdmission.Classify(service, method, active).ShouldBe(expected);
    }

    [Fact]
    public void Register_and_invite_take_a_seat()
    {
        LicenseUserAdmission.Classify("AccountAppService", "RegisterAsync", null).ShouldBe(LicenseSeatCheck.Take);
        LicenseUserAdmission.Classify("IdentityUserAppService", "InviteUserAsync", null).ShouldBe(LicenseSeatCheck.Take);
    }

    [Fact]
    public void Requested_active_flag_is_read_from_the_user_input()
    {
        LicenseUserAdmission.ReadRequestedActive(new object[] { new UserInput(true) }).ShouldBe(true);
        LicenseUserAdmission.ReadRequestedActive(new object[] { new UserInput(false) }).ShouldBe(false);
        LicenseUserAdmission.ReadRequestedActive(new object[] { "no-flag" }).ShouldBeNull();
        LicenseUserAdmission.IsAdmissionService("IdentityUserAppService").ShouldBeTrue();
        LicenseUserAdmission.IsAdmissionService("OrderAppService").ShouldBeFalse();
    }

    private sealed class UserInput(bool isActive)
    {
        public bool IsActive { get; } = isActive;
    }
}
