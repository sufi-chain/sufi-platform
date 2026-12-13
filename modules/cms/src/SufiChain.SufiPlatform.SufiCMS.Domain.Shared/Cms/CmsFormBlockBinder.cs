using System.Net;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>A published form the SiteBuilder may attach to a contact section.</summary>
public readonly struct CmsPublishedForm
{
    public CmsPublishedForm(string key, string? label)
    {
        Key = key;
        Label = label;
    }

    public string Key { get; }

    public string? Label { get; }
}

/// <summary>
/// SiteBuilder must leave a real <c>&lt;cms-block name="form" form="key"&gt;</c>
/// when a published form is available. A wrong attribute name, a raw <c>&lt;form&gt;</c>,
/// or a contact section with no block is rewritten before the draft is stored so the
/// preview can render the same form the tool reports.
/// </summary>
public static class CmsFormBlockBinder
{
    public const string FormAttribute = "form";

    private static readonly string[] KeyAliases = { "form", "formkey", "form-key", "data-form", "key" };

    private static readonly string[] ContactTokens = { "contact", "تماس", "contacto", "اتصال", "ارتباط", "تواصل", "اتصل" };

    private static readonly Regex BlockElement = new(
        @"<cms-block\b(?<attrs>[^>]*?)(?:/>|>[\s\S]*?</cms-block\s*>)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex Attribute = new(
        @"(?<name>[\w:.-]+)\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)'|(?<value>[^\s""'=<>`]+))",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ContactHeading = new(
        @"<(?:h[1-6]|section)\b[^>]*>[^<]{0,120}(?:contact|تماس|contacto|اتصال|ارتباط|تواصل|اتصل)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex RawForm = new(
        @"<form\b[^>]*>[\s\S]*?</form\s*>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Bind(string? html, IReadOnlyCollection<string>? publishedFormKeys) =>
        Bind(html, (publishedFormKeys ?? Array.Empty<string>()).Select(key => new CmsPublishedForm(key, null)));

    public static string Bind(string? html, IEnumerable<CmsPublishedForm>? publishedForms)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return html ?? string.Empty;
        }

        var forms = (publishedForms ?? Array.Empty<CmsPublishedForm>())
            .Where(form => !string.IsNullOrWhiteSpace(form.Key))
            .GroupBy(form => form.Key.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new CmsPublishedForm(group.Key, group.First().Label))
            .ToList();
        if (forms.Count == 0)
        {
            return html;
        }

        var chosen = Choose(html, forms);
        var sawFormBlock = false;
        var rewritten = BlockElement.Replace(html, match =>
        {
            var attributes = ReadAttributes(match.Groups["attrs"].Value);
            if (!IsFormBlock(attributes))
            {
                return match.Value;
            }

            sawFormBlock = true;
            var key = ResolveKey(attributes, html, forms) ?? chosen;
            return key == null ? match.Value : BuildBlock(attributes, key);
        });

        if (sawFormBlock)
        {
            return ReadBoundKey(rewritten) == null ? rewritten : RemoveRawForms(rewritten);
        }

        if (chosen == null)
        {
            return rewritten;
        }

        var block = BuildBlock(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase), chosen);
        var raw = RawForm.Match(rewritten);
        if (raw.Success && !raw.Value.Contains("cms-block", StringComparison.OrdinalIgnoreCase))
        {
            return rewritten.Remove(raw.Index, raw.Length).Insert(raw.Index, block);
        }

        var sectionClose = Regex.Match(rewritten, @"</section\s*>", RegexOptions.IgnoreCase | RegexOptions.RightToLeft);
        return sectionClose.Success
            ? rewritten.Insert(sectionClose.Index, block)
            : rewritten + block;
    }

    /// <summary>The form key of the first form block, when the stored HTML actually has one.</summary>
    public static string? ReadBoundKey(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        foreach (Match match in BlockElement.Matches(html))
        {
            var attributes = ReadAttributes(match.Groups["attrs"].Value);
            if (!IsFormBlock(attributes))
            {
                continue;
            }

            if (attributes.TryGetValue(FormAttribute, out var key) && !string.IsNullOrWhiteSpace(key))
            {
                return key.Trim();
            }
        }

        return null;
    }

    /// <summary>True when <paramref name="html"/> contains a form block bound to <paramref name="key"/>.</summary>
    public static bool ContainsBoundKey(string? html, string? key)
    {
        if (string.IsNullOrWhiteSpace(html) || string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        foreach (Match match in BlockElement.Matches(html))
        {
            var attributes = ReadAttributes(match.Groups["attrs"].Value);
            if (IsFormBlock(attributes)
                && attributes.TryGetValue(FormAttribute, out var value)
                && value.Trim().Equals(key.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Static preview of the same form block the draft stores. The review iframe sets
    /// <c>innerHTML</c> and does not mount the Blazor form island, so the block is expanded
    /// to a visible section that carries the same key.
    /// </summary>
    public static string ToPreviewHtml(string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return html ?? string.Empty;
        }

        return BlockElement.Replace(html, match =>
        {
            var attributes = ReadAttributes(match.Groups["attrs"].Value);
            if (!IsFormBlock(attributes)
                || !attributes.TryGetValue(FormAttribute, out var key)
                || string.IsNullOrWhiteSpace(key))
            {
                return match.Value;
            }

            var encoded = Escape(key.Trim());
            return "<section class=\"cms-form\" data-cms-form=\"" + encoded + "\"><p class=\"cms-form__preview\">" + encoded + "</p></section>";
        });
    }

    private static string? Choose(string html, List<CmsPublishedForm> forms)
    {
        var mentioned = forms.Where(form => html.Contains(form.Key, StringComparison.OrdinalIgnoreCase)).ToList();
        if (mentioned.Count == 1)
        {
            return mentioned[0].Key;
        }

        if (!WantsForm(html))
        {
            return null;
        }

        if (forms.Count == 1)
        {
            return forms[0].Key;
        }

        var contact = forms.Where(IsContactForm).ToList();
        return contact.Count == 1 ? contact[0].Key : null;
    }

    private static string? ResolveKey(Dictionary<string, string> attributes, string html, List<CmsPublishedForm> forms)
    {
        foreach (var alias in KeyAliases)
        {
            if (!attributes.TryGetValue(alias, out var value) || string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var match = forms.FirstOrDefault(form => form.Key.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(match.Key))
            {
                return match.Key;
            }
        }

        return Choose(html, forms);
    }

    private static bool IsFormBlock(Dictionary<string, string> attributes)
    {
        return attributes.TryGetValue("name", out var name)
               && (name.Equals(CmsBlockNames.Form, StringComparison.OrdinalIgnoreCase)
                   || name.Equals("SufiCMS.Form", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsContactForm(CmsPublishedForm form)
    {
        return ContactTokens.Any(token =>
            form.Key.Contains(token, StringComparison.OrdinalIgnoreCase)
            || (form.Label != null && form.Label.Contains(token, StringComparison.OrdinalIgnoreCase)));
    }

    private static bool WantsForm(string html)
    {
        return html.Contains("<form", StringComparison.OrdinalIgnoreCase)
               || ContactHeading.IsMatch(html)
               || html.Contains("تماس با ما", StringComparison.Ordinal)
               || html.Contains("فرم تماس", StringComparison.Ordinal)
               || html.Contains("get in touch", StringComparison.OrdinalIgnoreCase);
    }

    private static string RemoveRawForms(string html)
    {
        return RawForm.Replace(html, match =>
            match.Value.Contains("cms-block", StringComparison.OrdinalIgnoreCase) ? match.Value : string.Empty);
    }

    private static Dictionary<string, string> ReadAttributes(string attributeText)
    {
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match attribute in Attribute.Matches(attributeText))
        {
            attributes[attribute.Groups["name"].Value] = WebUtility.HtmlDecode(attribute.Groups["value"].Value);
        }

        return attributes;
    }

    private static string BuildBlock(Dictionary<string, string> attributes, string formKey)
    {
        var kept = new List<string> { "name=\"form\"", FormAttribute + "=\"" + Escape(formKey) + "\"" };
        foreach (var pair in attributes)
        {
            if (pair.Key.Equals("name", StringComparison.OrdinalIgnoreCase)
                || KeyAliases.Contains(pair.Key, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            kept.Add(pair.Key + "=\"" + Escape(pair.Value) + "\"");
        }

        return "<cms-block " + string.Join(" ", kept) + "></cms-block>";
    }

    private static string Escape(string value) =>
        WebUtility.HtmlEncode(value).Replace("\"", "&quot;", StringComparison.Ordinal);
}
