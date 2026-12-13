using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Html.Parser;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCMS.Html;

/// <summary>
/// Turns one uploaded HTML file into annotated section markup.
/// This path does not call a model. A slow parse becomes a localized error instead of a silent timeout.
/// </summary>
public class CmsHtmlSectionImport : ITransientDependency
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(20);

    protected CmsHtmlAnnotator Annotator { get; }

    public CmsHtmlSectionImport(CmsHtmlAnnotator annotator)
    {
        Annotator = annotator;
    }

    public virtual Task<string> ReadAllTextAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        return CmsHtmlSectionText.ReadAllTextAsync(stream, cancellationToken);
    }

    public virtual string Prepare(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            throw new BusinessException(CMSErrorCodes.HtmlSectionEmpty);
        }

        if (html.Length > CMSConsts.MaxHtmlLength)
        {
            throw new BusinessException(CMSErrorCodes.HtmlSectionTooLarge)
                .WithData("max", CMSConsts.MaxHtmlLength);
        }

        var annotated = Annotator.Annotate(ExtractFragment(html));
        if (string.IsNullOrWhiteSpace(annotated))
        {
            throw new BusinessException(CMSErrorCodes.HtmlSectionEmpty);
        }

        if (annotated.Length > CMSConsts.MaxHtmlLength)
        {
            throw new BusinessException(CMSErrorCodes.HtmlSectionTooLarge)
                .WithData("max", CMSConsts.MaxHtmlLength);
        }

        return annotated;
    }

    public virtual Task<string> PrepareAsync(string? html, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        return WithImportTimeout(Task.Run(() => Prepare(html), cancellationToken), timeout ?? DefaultTimeout, cancellationToken);
    }

    public static async Task<string> WithImportTimeout(Task<string> pending, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        try
        {
            return await pending.WaitAsync(timeout, cancellationToken);
        }
        catch (TimeoutException)
        {
            throw new BusinessException(CMSErrorCodes.HtmlSectionImportTimedOut);
        }
    }

    /// <summary>
    /// A single-file section is often a full document. Keep body markup and head style blocks.
    /// Large data URIs are tokenized before AngleSharp sees the document.
    /// </summary>
    protected virtual string ExtractFragment(string html)
    {
        if (html.IndexOf("<html", StringComparison.OrdinalIgnoreCase) < 0
            && html.IndexOf("<body", StringComparison.OrdinalIgnoreCase) < 0)
        {
            return html;
        }

        var shielded = CmsInlineDataUris.Shield(html);
        var document = new HtmlParser().ParseDocument(shielded.Html);
        var builder = new StringBuilder();
        if (document.Head != null)
        {
            foreach (var style in document.Head.QuerySelectorAll("style"))
            {
                builder.Append(style.OuterHtml);
            }
        }

        if (document.Body != null)
        {
            builder.Append(document.Body.InnerHtml);
        }

        return shielded.Restore(builder.ToString());
    }
}
