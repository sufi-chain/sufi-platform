namespace SufiChain.SufiPlatform.SufiForms.Records.Dtos;

/// <summary>
/// Schema-driven query DSL for <c>FormRecord</c> lists.
/// Only <see cref="FormField.IsIndexable"/> fields may appear in <see cref="Filters"/> and <see cref="SortField"/>.
/// </summary>
public class FormQueryInput
{
    /// <summary>
    /// Filter clauses applied to indexable fields.
    /// Tag filters use the special field name <c>tagId</c> or <c>tagName</c>.
    /// </summary>
    public List<FormQueryFilter> Filters { get; set; } = new();

    /// <summary>Field name to sort by (must be indexable).</summary>
    public string? SortField { get; set; }

    /// <summary>Sort direction: <c>asc</c> or <c>desc</c>. Default <c>asc</c>.</summary>
    public string SortDirection { get; set; } = "asc";

    public int SkipCount { get; set; } = 0;

    public int MaxResultCount { get; set; } = 50;
}

/// <summary>
/// A single filter predicate in the Query DSL.
/// </summary>
public class FormQueryFilter
{
    /// <summary>
    /// FormField.Name; or <c>tagId</c> / <c>tagName</c> for TagLink-based filters.
    /// </summary>
    public string Field { get; set; } = null!;

    /// <summary>
    /// Operator: <c>eq</c>, <c>neq</c>, <c>gt</c>, <c>gte</c>, <c>lt</c>, <c>lte</c>, <c>contains</c>, <c>in</c>.
    /// </summary>
    public string Op { get; set; } = "eq";

    /// <summary>
    /// Filter value. For <c>in</c> operator, this should be a JSON array string.
    /// </summary>
    public string? Value { get; set; }
}
