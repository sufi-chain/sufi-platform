using System;
using System.Collections.Generic;
using System.Linq;
using SufiChain.SufiPlatform.SufiCMS.Seo;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>One SEO grid row. All languages of a page share a row unless a language filter is set.</summary>
public sealed class SeoPageRow
{
    public SeoPageRow(IReadOnlyList<PageSeoOverviewDto> variants)
    {
        if (variants.Count == 0)
        {
            throw new ArgumentException("A page row needs at least one language.", nameof(variants));
        }

        Variants = variants;
    }

    public IReadOnlyList<PageSeoOverviewDto> Variants { get; }

    public PageSeoOverviewDto Primary => Variants[0];

    public Guid PageId => Primary.PageId;

    public string Slug => Primary.Slug;

    public bool IsSingleVariant => Variants.Count == 1;

    public string Titles => string.Join(" · ", Variants.Select(variant => variant.Title).Distinct());
}

/// <summary>Pure filter helpers for <see cref="SeoPage"/> so count and list always share one slice.</summary>
public static class SeoPageFilters
{
    /// <summary>An empty language filter means every language is on the grid, so rows group by page.</summary>
    public static bool GroupsByPage(string? cultureFilter) => string.IsNullOrWhiteSpace(cultureFilter);

    public static IEnumerable<PageSeoOverviewDto> BaseFilter(
        IEnumerable<PageSeoOverviewDto> overview,
        string? cultureFilter,
        string? search)
    {
        return overview
            .Where(o => string.IsNullOrWhiteSpace(cultureFilter)
                        || string.Equals(o.Culture, cultureFilter, StringComparison.OrdinalIgnoreCase))
            .Where(o => string.IsNullOrWhiteSpace(search)
                        || o.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                        || o.Slug.Contains(search, StringComparison.OrdinalIgnoreCase));
    }

    public static IEnumerable<PageSeoOverviewDto> ApplyIssuesOnly(
        IEnumerable<PageSeoOverviewDto> baseFiltered,
        bool issuesOnly,
        Func<PageSeoOverviewDto, IReadOnlyList<string>> issues) =>
        baseFiltered.Where(o => !issuesOnly || issues(o).Count > 0);

    public static IReadOnlyList<SeoPageRow> ToRows(
        IEnumerable<PageSeoOverviewDto> baseFiltered,
        bool issuesOnly,
        bool groupByPage,
        Func<PageSeoOverviewDto, IReadOnlyList<string>> issues)
    {
        if (!groupByPage)
        {
            return ApplyIssuesOnly(baseFiltered, issuesOnly, issues)
                .Select(item => new SeoPageRow([item]))
                .ToList();
        }

        return baseFiltered
            .GroupBy(item => item.PageId)
            .Select(group => new SeoPageRow(
                group.OrderBy(item => item.Culture, StringComparer.OrdinalIgnoreCase).ToList()))
            .Where(row => !issuesOnly || row.Variants.Any(item => issues(item).Count > 0))
            .OrderBy(row => row.Slug, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static int IssueCount(
        IEnumerable<PageSeoOverviewDto> baseFiltered,
        Func<PageSeoOverviewDto, IReadOnlyList<string>> issues,
        bool groupByPage = false)
    {
        if (!groupByPage)
        {
            return baseFiltered.Count(item => issues(item).Count > 0);
        }

        return baseFiltered
            .GroupBy(item => item.PageId)
            .Count(group => group.Any(item => issues(item).Count > 0));
    }
}
