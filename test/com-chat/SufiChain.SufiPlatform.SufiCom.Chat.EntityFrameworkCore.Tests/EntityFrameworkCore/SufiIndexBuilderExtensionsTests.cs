using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;
using Volo.Abp.EntityFrameworkCore;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.EntityFrameworkCore;

public class SufiIndexBuilderExtensionsTests
{
    private const string NullsDistinct = "Npgsql:NullsDistinct";

    [Theory]
    [InlineData(null)]
    [InlineData(EfCoreDatabaseProvider.SqlServer)]
    [InlineData(EfCoreDatabaseProvider.Sqlite)]
    public void Sql_server_sqlite_and_unknown_providers_keep_the_bracketed_form(EfCoreDatabaseProvider? provider)
    {
        var indexes = Build(provider);

        indexes["active"].GetFilter().ShouldBe("[IsDeleted] = 0");
        indexes["host"].GetFilter().ShouldBe("[TenantId] IS NULL AND [IsDeleted] = 0");
        indexes["rules"].GetFilter().ShouldBe("[IsDefault] = 1 AND [IsDeleted] = 0 AND [Code] IS NOT NULL AND [Code] <> '' AND [Status] = 2");
        indexes["all"].GetFilter().ShouldBeNull();
        indexes.Values.ShouldAllBe(index => index.IsUnique && index.FindAnnotation(NullsDistinct) == null);
    }

    [Fact]
    public void PostgreSql_gets_quoted_identifiers_and_boolean_literals()
    {
        var indexes = Build(EfCoreDatabaseProvider.PostgreSql);

        indexes["active"].GetFilter().ShouldBe("\"IsDeleted\" = FALSE");
        indexes["host"].GetFilter().ShouldBe("\"TenantId\" IS NULL AND \"IsDeleted\" = FALSE");
        indexes["rules"].GetFilter().ShouldBe("\"IsDefault\" = TRUE AND \"IsDeleted\" = FALSE AND \"Code\" IS NOT NULL AND \"Code\" <> '' AND \"Status\" = 2");
        indexes["all"].GetFilter().ShouldBeNull();
    }

    [Fact]
    public void PostgreSql_treats_nulls_as_equal_only_where_nulls_can_remain()
    {
        var indexes = Build(EfCoreDatabaseProvider.PostgreSql);

        indexes["active"].FindAnnotation(NullsDistinct)!.Value.ShouldBe(false);
        indexes["all"].FindAnnotation(NullsDistinct)!.Value.ShouldBe(false);
        indexes["host"].FindAnnotation(NullsDistinct).ShouldBeNull();
        indexes["rules"].FindAnnotation(NullsDistinct).ShouldBeNull();
    }

    private static Dictionary<string, IMutableIndex> Build(EfCoreDatabaseProvider? provider)
    {
        var builder = new ModelBuilder();
        if (provider != null)
        {
            builder.SetDatabaseProvider(provider.Value);
        }

        var entity = builder.Entity<Row>();
        entity.Property(x => x.Name).IsRequired();
        return new Dictionary<string, IMutableIndex>
        {
            ["active"] = entity.HasIndex(x => new { x.TenantId, x.Name }).IsUniqueForActiveRows(builder).Metadata,
            ["host"] = entity.HasIndex(x => x.Name).IsUniqueForHostRows(builder, SufiIndexRule.ActiveRows).Metadata,
            ["rules"] = entity.HasIndex(x => x.Code).IsUniqueWhere(
                builder,
                SufiIndexRule.IsTrue("IsDefault"),
                SufiIndexRule.ActiveRows,
                SufiIndexRule.IsNotNull("Code"),
                SufiIndexRule.IsNotEmpty("Code"),
                SufiIndexRule.HasValue("Status", 2)).Metadata,
            ["all"] = entity.HasIndex(x => new { x.TenantId, x.Status }).IsUniqueIncludingNulls(builder).Metadata
        };
    }

    private sealed class Row
    {
        public int Id { get; set; }
        public Guid? TenantId { get; set; }
        public string Name { get; set; } = "";
        public string? Code { get; set; }
        public int Status { get; set; }
        public bool IsDefault { get; set; }
        public bool IsDeleted { get; set; }
    }
}
