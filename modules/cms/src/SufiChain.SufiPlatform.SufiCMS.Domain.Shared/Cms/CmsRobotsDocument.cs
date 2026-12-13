using System;
using System.Collections.Generic;
using System.Linq;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Rules added when <c>robots.txt</c> is served. They are not stored in the editor, so a save of the
/// operator's text still produces a sitemap line and a <c>Disallow</c> for <c>/search</c> on every culture.
/// </summary>
public static class CmsRobotsDocument
{
    public static string Apply(string? body, string? sitemapAbsoluteUrl, bool disallowSearch, IEnumerable<string>? extraCultures = null)
    {
        var source = string.IsNullOrWhiteSpace(body)
            ? "User-agent: *\nAllow: /\n"
            : body!.Replace("\r\n", "\n", StringComparison.Ordinal);
        var preamble = new List<string>();
        var groups = new List<List<string>>();
        List<string>? group = null;
        foreach (var raw in source.Split('\n'))
        {
            if (raw.Trim().StartsWith("Sitemap:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (raw.Trim().StartsWith("User-agent:", StringComparison.OrdinalIgnoreCase))
            {
                group = new List<string>();
                groups.Add(group);
            }

            if (group == null)
            {
                preamble.Add(raw);
                continue;
            }

            group.Add(raw);
        }

        if (groups.Count == 0)
        {
            group = new List<string> { "User-agent: *" };
            groups.Add(group);
            foreach (var raw in preamble)
            {
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    group.Add(raw);
                }
            }

            preamble.Clear();
        }

        if (disallowSearch)
        {
            var directives = CmsSearchPaths.DisallowPaths(extraCultures)
                .Select(path => "Disallow: " + path)
                .ToList();
            foreach (var block in groups)
            {
                while (block.Count > 0 && block[block.Count - 1].Trim().Length == 0)
                {
                    block.RemoveAt(block.Count - 1);
                }

                foreach (var directive in directives)
                {
                    if (!block.Any(line => line.Trim().Equals(directive, StringComparison.OrdinalIgnoreCase)))
                    {
                        block.Add(directive);
                    }
                }
            }
        }

        var lines = new List<string>();
        lines.AddRange(preamble);
        for (var i = 0; i < groups.Count; i++)
        {
            if (lines.Count > 0 && lines[lines.Count - 1].Trim().Length > 0)
            {
                lines.Add(string.Empty);
            }

            lines.AddRange(groups[i]);
        }

        while (lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        if (!string.IsNullOrWhiteSpace(sitemapAbsoluteUrl))
        {
            lines.Add(string.Empty);
            lines.Add("Sitemap: " + sitemapAbsoluteUrl.Trim());
        }

        return string.Join("\n", lines) + "\n";
    }
}
