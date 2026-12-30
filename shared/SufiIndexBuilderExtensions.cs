using System.Globalization;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Volo.Abp.EntityFrameworkCore;

namespace Microsoft.EntityFrameworkCore;

/// <summary>
/// Provider-aware unique index rules. This file is compiled into each EntityFrameworkCore project.
/// SQL Server, SQLite and unknown providers get the bracketed form, so existing SQL Server migrations stay valid.
/// </summary>
internal static class SufiIndexBuilderExtensions
{
    // Same annotation Npgsql's AreNullsDistinct(false) writes. Module projects do not reference Npgsql.
    private const string NpgsqlNullsDistinct = "Npgsql:NullsDistinct";

    /// <summary>Unique among rows that are not soft deleted.</summary>
    internal static IndexBuilder<TEntity> IsUniqueForActiveRows<TEntity>(
        this IndexBuilder<TEntity> index,
        ModelBuilder builder,
        params SufiIndexRule[] then)
    {
        return index.IsUniqueWhere(builder, [SufiIndexRule.ActiveRows, .. then]);
    }

    /// <summary>Unique among host-level rows (no tenant).</summary>
    internal static IndexBuilder<TEntity> IsUniqueForHostRows<TEntity>(
        this IndexBuilder<TEntity> index,
        ModelBuilder builder,
        params SufiIndexRule[] then)
    {
        return index.IsUniqueWhere(builder, [SufiIndexRule.IsNull("TenantId"), .. then]);
    }

    /// <summary>Unique among rows that match every rule, in the given order.</summary>
    internal static IndexBuilder<TEntity> IsUniqueWhere<TEntity>(
        this IndexBuilder<TEntity> index,
        ModelBuilder builder,
        params SufiIndexRule[] rules)
    {
        var provider = builder.GetDatabaseProvider();
        index.IsUnique().HasFilter(RenderFilter(provider, rules));
        TreatNullsAsEqual(index, provider, rules);
        return index;
    }

    /// <summary>Unique across all rows, with nulls treated as equal values.</summary>
    internal static IndexBuilder<TEntity> IsUniqueIncludingNulls<TEntity>(
        this IndexBuilder<TEntity> index,
        ModelBuilder builder)
    {
        index.IsUnique().HasFilter(null);
        TreatNullsAsEqual(index, builder.GetDatabaseProvider(), []);
        return index;
    }

    internal static string RenderFilter(EfCoreDatabaseProvider? provider, params SufiIndexRule[] rules)
    {
        return string.Join(" AND ", rules.Select(rule => rule.Render(provider)));
    }

    private static void TreatNullsAsEqual<TEntity>(
        IndexBuilder<TEntity> index,
        EfCoreDatabaseProvider? provider,
        SufiIndexRule[] rules)
    {
        if (provider != EfCoreDatabaseProvider.PostgreSql)
        {
            return;
        }

        // SQL Server treats nulls as equal inside an explicitly filtered unique index.
        // PostgreSQL needs NULLS NOT DISTINCT to enforce the same rule.
        var hasNullable = index.Metadata.Properties.Any(property =>
            property.IsNullable && !rules.Any(rule => rule.ExcludesNulls && rule.Column == property.Name));
        if (hasNullable)
        {
            index.HasAnnotation(NpgsqlNullsDistinct, false);
        }
    }
}

internal sealed class SufiIndexRule
{
    private enum Kind { IsTrue, IsFalse, IsNull, IsNotNull, IsNotEmpty, Number }

    private readonly Kind _kind;
    private readonly int _value;

    private SufiIndexRule(Kind kind, string column, int value = 0)
    {
        _kind = kind;
        Column = column;
        _value = value;
    }

    internal string Column { get; }

    internal bool ExcludesNulls => _kind is Kind.IsNotNull or Kind.IsNotEmpty;

    internal static SufiIndexRule ActiveRows { get; } = new(Kind.IsFalse, "IsDeleted");

    internal static SufiIndexRule IsTrue(string column) => new(Kind.IsTrue, column);

    internal static SufiIndexRule IsNull(string column) => new(Kind.IsNull, column);

    internal static SufiIndexRule IsNotNull(string column) => new(Kind.IsNotNull, column);

    internal static SufiIndexRule IsNotEmpty(string column) => new(Kind.IsNotEmpty, column);

    internal static SufiIndexRule HasValue(string column, int value) => new(Kind.Number, column, value);

    internal string Render(EfCoreDatabaseProvider? provider)
    {
        var postgres = provider == EfCoreDatabaseProvider.PostgreSql;
        var column = postgres ? $"\"{Column}\"" : $"[{Column}]";
        return _kind switch
        {
            Kind.IsTrue => $"{column} = {(postgres ? "TRUE" : "1")}",
            Kind.IsFalse => $"{column} = {(postgres ? "FALSE" : "0")}",
            Kind.IsNull => $"{column} IS NULL",
            Kind.IsNotNull => $"{column} IS NOT NULL",
            Kind.IsNotEmpty => $"{column} <> ''",
            _ => $"{column} = {_value.ToString(CultureInfo.InvariantCulture)}"
        };
    }
}
