using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCMS.Public.Blazor.Rendering;

/// <summary>
/// Hides editor tips, hints, and starter placeholder instructions from visitors.
/// The builder preview keeps the same markup.
/// </summary>
public static partial class CmsEditorTips
{
    public static string ForVisitor(string? html, bool editorPreview) =>
        editorPreview || string.IsNullOrEmpty(html) ? html ?? "" : HideFromVisitors(html);

    public static string HideFromVisitors(string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return "";
        }

        return RemoveElements(html, ShouldHide);
    }

    private static bool ShouldHide(string tag, string attributes, string inner)
    {
        if (IsMarked(attributes))
        {
            return true;
        }

        if (HasClass(attributes, "cms-hero__panel") && ContainsKicker(inner))
        {
            return true;
        }

        if (tag.Equals("p", StringComparison.OrdinalIgnoreCase) || tag.Equals("li", StringComparison.OrdinalIgnoreCase))
        {
            return Instructions.Contains(Normalize(inner));
        }

        return false;
    }

    private static bool IsMarked(string attributes) =>
        MarkerAttribute().IsMatch(attributes) || HasClass(attributes, "cms-editor-only")
        || HasClass(attributes, "cms-editor-tip")
        || HasClass(attributes, "cms-editor-hint")
        || HasClass(attributes, "cms-placeholder")
        || HasClass(attributes, "cms-form__preview")
        || HasClass(attributes, "cms-engagement__preview");

    private static bool HasClass(string attributes, string token)
    {
        var match = ClassAttribute().Match(attributes);
        if (!match.Success)
        {
            return false;
        }

        var classes = match.Groups["value"].Value.Split((char[])[' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        return classes.Any(item => item.Equals(token, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ContainsKicker(string html)
    {
        var text = Normalize(html);
        return Kickers.Any(kicker => text.Contains(kicker, StringComparison.Ordinal));
    }

    private static string Normalize(string html)
    {
        var text = Tag().Replace(html, " ");
        text = WebUtility.HtmlDecode(text);
        return Whitespace().Replace(text, " ").Trim();
    }

    private static string RemoveElements(string html, Func<string, string, string, bool> hide)
    {
        var result = new StringBuilder(html.Length);
        var index = 0;
        while (index < html.Length)
        {
            var start = html.IndexOf('<', index);
            if (start < 0)
            {
                result.Append(html, index, html.Length - index);
                break;
            }

            result.Append(html, index, start - index);
            if (start + 1 < html.Length && (html[start + 1] == '/' || html[start + 1] == '!' || html[start + 1] == '?'))
            {
                var end = html.IndexOf('>', start);
                if (end < 0)
                {
                    result.Append(html, start, html.Length - start);
                    break;
                }

                result.Append(html, start, end - start + 1);
                index = end + 1;
                continue;
            }

            if (!TryReadStart(html, start, out var tag, out var attributes, out var contentStart, out var selfClosing))
            {
                result.Append('<');
                index = start + 1;
                continue;
            }

            if (selfClosing)
            {
                if (!hide(tag, attributes, ""))
                {
                    result.Append('<').Append(tag).Append(StripPlaceholderAttributes(tag, attributes)).Append(" />");
                }

                index = contentStart;
                continue;
            }

            if (!TryReadBlock(html, tag, contentStart, out var innerEnd, out var closeEnd))
            {
                result.Append(html, start, contentStart - start);
                index = contentStart;
                continue;
            }

            var inner = html[contentStart..innerEnd];
            if (!hide(tag, attributes, inner))
            {
                result.Append('<').Append(tag).Append(StripPlaceholderAttributes(tag, attributes)).Append('>');
                result.Append(RemoveElements(inner, hide));
                result.Append("</").Append(tag).Append('>');
            }

            index = closeEnd;
        }

        return result.ToString();
    }

    private static string StripPlaceholderAttributes(string tag, string attributes)
    {
        if (tag.Equals("input", StringComparison.OrdinalIgnoreCase)
            || tag.Equals("textarea", StringComparison.OrdinalIgnoreCase)
            || tag.Equals("select", StringComparison.OrdinalIgnoreCase))
        {
            return attributes;
        }

        return PlaceholderAttribute().Replace(attributes, "");
    }

    private static bool TryReadStart(string html, int start, out string tag, out string attributes, out int contentStart, out bool selfClosing)
    {
        tag = "";
        attributes = "";
        contentStart = start;
        selfClosing = false;
        var i = start + 1;
        while (i < html.Length && char.IsWhiteSpace(html[i]))
        {
            i++;
        }

        var nameStart = i;
        while (i < html.Length && (char.IsLetterOrDigit(html[i]) || html[i] is '-' or ':' or '_'))
        {
            i++;
        }

        if (i == nameStart)
        {
            return false;
        }

        tag = html[nameStart..i];
        var attrStart = i;
        while (i < html.Length && html[i] != '>')
        {
            if (html[i] == '"' || html[i] == '\'')
            {
                var quote = html[i++];
                while (i < html.Length && html[i] != quote)
                {
                    i++;
                }
            }

            i++;
        }

        if (i >= html.Length)
        {
            return false;
        }

        var raw = html[attrStart..i].Trim();
        selfClosing = raw.EndsWith('/');
        if (selfClosing)
        {
            raw = raw[..^1].TrimEnd();
        }

        attributes = raw.Length == 0 ? "" : " " + raw;
        contentStart = i + 1;
        return true;
    }

    private static bool TryReadBlock(string html, string tag, int contentStart, out int innerEnd, out int closeEnd)
    {
        var depth = 1;
        var i = contentStart;
        while (i < html.Length)
        {
            var next = html.IndexOf('<', i);
            if (next < 0)
            {
                break;
            }

            if (next + 1 < html.Length && html[next + 1] == '/')
            {
                if (IsTag(html, next + 2, tag))
                {
                    depth--;
                    var gt = html.IndexOf('>', next);
                    if (depth == 0)
                    {
                        innerEnd = next;
                        closeEnd = gt < 0 ? html.Length : gt + 1;
                        return true;
                    }

                    i = gt < 0 ? html.Length : gt + 1;
                    continue;
                }
            }
            else if (IsTag(html, next + 1, tag))
            {
                if (TryReadStart(html, next, out _, out _, out var after, out var selfClosing) && !selfClosing)
                {
                    depth++;
                }

                i = after;
                continue;
            }

            i = next + 1;
        }

        innerEnd = 0;
        closeEnd = 0;
        return false;
    }

    private static bool IsTag(string html, int index, string tag)
    {
        if (index + tag.Length > html.Length || !html.AsSpan(index, tag.Length).Equals(tag, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var after = index + tag.Length;
        return after >= html.Length || (!char.IsLetterOrDigit(html[after]) && html[after] is not '-' and not ':' and not '_');
    }

    private static readonly HashSet<string> Kickers = new(StringComparer.Ordinal)
    {
        "In the editor",
        "در ویرایشگر",
        "في المحرر",
        "En el editor"
    };

    private static readonly HashSet<string> Instructions = new(StringComparer.Ordinal)
    {
        "Edit this text directly in the preview, or ask the site builder to shape the page for your business.",
        "Three short points. Replace them with the outcomes your visitors care about.",
        "Stories and updates appear here once you publish them.",
        "Tell visitors what happens after they click.",
        "Click any sentence to rewrite it.",
        "Add a section from the library.",
        "Ask the assistant to reshape the page.",
        "Send a message. The form is published when you choose a form in this block.",
        "In the editor",
        "این متن را مستقیم در پیش‌نمایش ویرایش کنید، یا از سایت‌ساز بخواهید صفحه را برای کسب‌وکار شما شکل دهد.",
        "سه نکتهٔ کوتاه. آن‌ها را با نتیجه‌هایی عوض کنید که برای بازدیدکننده مهم است.",
        "داستان‌ها و به‌روزرسانی‌ها پس از انتشار اینجا دیده می‌شوند.",
        "به بازدیدکننده بگویید پس از کلیک چه اتفاقی می‌افتد.",
        "روی هر جمله کلیک کنید و آن را بازنویسی کنید.",
        "یک بخش از کتابخانه اضافه کنید.",
        "از دستیار بخواهید صفحه را بازآرایی کند.",
        "در ویرایشگر",
        "حرّر هذا النص مباشرة في المعاينة، أو اطلب من بانِ الموقع تشكيل الصفحة لنشاطك.",
        "ثلاث نقاط قصيرة. استبدلها بالنتائج التي تهم زوارك.",
        "تظهر القصص والتحديثات هنا بعد نشرها.",
        "أخبر الزوار بما يحدث بعد النقر.",
        "انقر أي جملة لتعيد كتابتها.",
        "أضف قسمًا من المكتبة.",
        "اطلب من المساعد إعادة تشكيل الصفحة.",
        "في المحرر",
        "Edita este texto directamente en la vista previa, o pide al constructor del sitio que adapte la página a tu negocio.",
        "Tres puntos breves. Cámbialos por los resultados que importan a tus visitantes.",
        "Las historias y las actualizaciones aparecen aquí cuando las publicas.",
        "Dile a los visitantes qué ocurre después de hacer clic.",
        "Haz clic en cualquier frase para reescribirla.",
        "Añade una sección desde la biblioteca.",
        "Pide al asistente que rehaga la página.",
        "En el editor"
    };

    [GeneratedRegex(@"\sdata-cms-(?:editor-only|editor-tip|editor-hint|placeholder)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MarkerAttribute();

    [GeneratedRegex(@"\sclass\s*=\s*(?:""(?<value>[^""]*)""|'(?<value>[^']*)')", RegexOptions.IgnoreCase)]
    private static partial Regex ClassAttribute();

    [GeneratedRegex(@"\s(?:placeholder|data-placeholder)\s*=\s*(?:""[^""]*""|'[^']*')", RegexOptions.IgnoreCase)]
    private static partial Regex PlaceholderAttribute();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
