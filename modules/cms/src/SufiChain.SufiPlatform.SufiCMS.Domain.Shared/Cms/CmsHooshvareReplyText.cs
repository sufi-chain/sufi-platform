using System;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

namespace SufiChain.SufiPlatform.SufiCMS;

/// <summary>
/// Cleans a CMS Hooshvare reply before it is shown. Section ids such as <c>s-64b28e49</c> are internal anchors;
/// the user sees the section heading instead, or a neutral "this section" when the heading is unknown. See #340.
/// </summary>
public static class CmsHooshvareReplyText
{
    // An id written by CmsHtmlAnnotator ("s-" + 8 hex), optionally wrapped in backticks or quotes.
    private static readonly Regex SectionId = new(
        @"[`'""]?(?<![\w-])(?<id>s-[0-9a-f]{8})(?![\w-])[`'""]?",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>The tool status the model sometimes copies into the reply. It is not user-facing text.</summary>
    public const string WaitingForUserConfirmation = "WaitingForUserConfirmation";

    /// <summary>Status token returned to the model. It is not the raw confirmation enum.</summary>
    public const string PendingConfirmationStatus = "pending_confirmation";

    private static readonly Regex WaitingStatus = new(
        @"\b" + WaitingForUserConfirmation + @"\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex PendingStatus = new(
        @"\b" + PendingConfirmationStatus + @"\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>Tool-result field the model copies into the reply. It is not user-facing text.</summary>
    private static readonly Regex FormAttachedToken = new(
        @"""FormAttached""\s*:\s*(?:true|false)|(?<=[{,\s])FormAttached\s*:\s*(?:true|false)|\bFormAttached\b",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex HtmlRegion = new(
        @"<(?:section|cms-block|form|div|html|body|main|article|header|footer|style|script)\b[^>]*>[\s\S]*?</(?:section|cms-block|form|div|html|body|main|article|header|footer|style|script)\s*>",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex HtmlTag = new(
        @"</?[A-Za-z][A-Za-z0-9:-]*\b[^>]*>",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Text for the docked panel, and whether it is a warning rather than a model reply.</summary>
    public readonly struct PanelText
    {
        public PanelText(string text, bool isNotice)
        {
            Text = text;
            IsNotice = isNotice;
        }

        public string Text { get; }

        public bool IsNotice { get; }
    }

    public static string ReplaceSectionIds(
        string? reply,
        IReadOnlyDictionary<string, string?> headings,
        string headingFormat,
        string fallback)
    {
        if (string.IsNullOrEmpty(reply))
        {
            return reply ?? string.Empty;
        }

        return SectionId.Replace(reply, match =>
        {
            var id = match.Groups["id"].Value;
            return headings.TryGetValue(id, out var heading) && !string.IsNullOrWhiteSpace(heading)
                ? string.Format(headingFormat, heading!.Trim())
                : fallback;
        });
    }

    public static bool ContainsWaitingConfirmation(string? reply) =>
        !string.IsNullOrEmpty(reply) && WaitingStatus.IsMatch(reply);

    /// <summary>
    /// sufi-chain#340: replace the raw status with the localized warning. The rest of the reply stays.
    /// </summary>
    public static string ReplaceWaitingConfirmation(string? reply, string warning)
    {
        if (string.IsNullOrEmpty(reply) || string.IsNullOrWhiteSpace(warning) || !WaitingStatus.IsMatch(reply))
        {
            return reply ?? string.Empty;
        }

        return WaitingStatus.Replace(reply, warning.Trim());
    }

    /// <summary>
    /// Text for the docked panel. A copied confirmation status becomes <paramref name="warning"/>.
    /// A reply that dumps markup loses the tags; the status is still replaced when it was inside them.
    /// </summary>
    public static PanelText Present(string? reply, string warning)
    {
        if (string.IsNullOrEmpty(reply))
        {
            return new PanelText(reply ?? string.Empty, false);
        }

        var decoded = WebUtility.HtmlDecode(reply);
        var waiting = ContainsWaitingConfirmation(reply) || ContainsWaitingConfirmation(decoded);
        var pending = PendingStatus.IsMatch(reply) || PendingStatus.IsMatch(decoded);
        var formAttached = FormAttachedToken.IsMatch(reply) || FormAttachedToken.IsMatch(decoded);
        var hasHtml = ContainsHtmlDump(reply);
        if (!waiting && !pending && !formAttached && !hasHtml)
        {
            return new PanelText(reply, false);
        }

        var text = hasHtml ? StripHtml(reply) : reply;
        var note = string.IsNullOrWhiteSpace(warning) ? string.Empty : warning.Trim();
        if (waiting || pending)
        {
            if (note.Length > 0)
            {
                text = WaitingStatus.Replace(text, note);
                text = PendingStatus.Replace(text, note);
                if (!text.Contains(note, StringComparison.Ordinal))
                {
                    text = string.IsNullOrWhiteSpace(text) ? note : text.Trim() + " " + note;
                }
            }
            else
            {
                text = WaitingStatus.Replace(text, string.Empty);
                text = PendingStatus.Replace(text, string.Empty);
            }
        }

        if (formAttached)
        {
            text = FormAttachedToken.Replace(text, string.Empty);
        }

        if (hasHtml || waiting || pending)
        {
            text = Regex.Replace(text, @"\s+", " ").Trim();
        }
        else
        {
            text = Regex.Replace(text, @"[ ]{2,}", " ").Trim();
        }

        return new PanelText(text, waiting || pending || hasHtml);
    }

    private static bool ContainsHtmlDump(string reply) =>
        HtmlTag.IsMatch(reply) || HtmlTag.IsMatch(WebUtility.HtmlDecode(reply));

    private static string StripHtml(string reply)
    {
        var text = WebUtility.HtmlDecode(reply);
        string previous;
        var guard = 0;
        do
        {
            previous = text;
            text = HtmlRegion.Replace(text, " ");
        }
        while (!string.Equals(previous, text, StringComparison.Ordinal) && ++guard < 8);

        text = HtmlTag.Replace(text, " ");
        return text;
    }
}
