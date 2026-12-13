using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;
using A = DocumentFormat.OpenXml.Drawing;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

/// <summary>
/// Walks a .docx body in document order. Word stores Persian in logical order inside <c>w:t</c>, so text is emitted
/// as-is; <c>w:bidi</c>/<c>w:rtl</c> only affect layout. Embedded images are transcribed by vision when available.
/// </summary>
[ExposeServices(typeof(IHooshvareFileToMarkdownHandler))]
public class HooshvareDocxMarkdownHandler : IHooshvareFileToMarkdownHandler, ITransientDependency
{
    private const string ImagePlaceholder = "[image]";

    protected HooshvareVisionTranscriber Vision { get; }
    protected HooshvareKnowledgeOptions Options { get; }
    protected ILogger<HooshvareDocxMarkdownHandler> Logger { get; }

    public HooshvareDocxMarkdownHandler(
        HooshvareVisionTranscriber vision,
        IOptions<HooshvareKnowledgeOptions> options,
        ILogger<HooshvareDocxMarkdownHandler> logger)
    {
        Vision = vision;
        Options = options.Value;
        Logger = logger;
    }

    public virtual bool CanHandle(string extension, string mimeType) =>
        HooshvareKnowledgeLibraryConsts.WordExtensions.Contains(extension)
        || string.Equals(mimeType, "application/vnd.openxmlformats-officedocument.wordprocessingml.document", StringComparison.OrdinalIgnoreCase);

    public virtual async Task<string> ConvertAsync(HooshvareMarkdownConversionRequest request, CancellationToken cancellationToken = default)
    {
        using var stream = new MemoryStream(request.Content, writable: false);
        using var document = WordprocessingDocument.Open(stream, false);
        var mainPart = document.MainDocumentPart;
        var body = mainPart?.Document?.Body;
        if (mainPart == null || body == null)
        {
            return string.Empty;
        }

        var context = new DocxContext(
            mainPart,
            request.WorkspaceName,
            await Vision.IsAvailableAsync(request.WorkspaceName, cancellationToken),
            request.Usage,
            cancellationToken);

        var builder = new StringBuilder();
        await AppendBlocksAsync(builder, body.ChildElements, context);
        return builder.ToString();
    }

    protected virtual async Task AppendBlocksAsync(StringBuilder builder, IEnumerable<OpenXmlElement> elements, DocxContext context)
    {
        foreach (var element in elements)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            switch (element)
            {
                case Paragraph paragraph:
                    await AppendParagraphAsync(builder, paragraph, context);
                    break;
                case Table table:
                    await AppendTableAsync(builder, table, context);
                    break;
                case SdtBlock sdt when sdt.SdtContentBlock != null:
                    await AppendBlocksAsync(builder, sdt.SdtContentBlock.ChildElements, context);
                    break;
            }
        }
    }

    protected virtual async Task AppendParagraphAsync(StringBuilder builder, Paragraph paragraph, DocxContext context)
    {
        var text = (await RenderInlineAsync(paragraph, context, inTable: false)).Trim();
        if (text.Length == 0)
        {
            return;
        }

        var headingLevel = GetHeadingLevel(paragraph, context.MainPart);
        if (headingLevel > 0)
        {
            builder.Append('\n').Append(new string('#', headingLevel)).Append(' ').Append(text.Replace('\n', ' ')).Append("\n\n");
            return;
        }

        var list = GetListInfo(paragraph, context.MainPart);
        if (list != null)
        {
            builder.Append(new string(' ', list.Value.Level * 2))
                .Append(list.Value.Ordered ? "1. " : "- ")
                .Append(text.Replace("\n", "\n" + new string(' ', list.Value.Level * 2 + 3)))
                .Append('\n');
            return;
        }

        builder.Append(text).Append("\n\n");
    }

    protected virtual async Task AppendTableAsync(StringBuilder builder, Table table, DocxContext context)
    {
        var rows = new List<List<string>>();
        var verticalMergeValues = new Dictionary<int, string>();
        foreach (var row in table.Elements<TableRow>())
        {
            var cells = new List<string>();
            foreach (var cell in row.Elements<TableCell>())
            {
                var properties = cell.TableCellProperties;
                var span = properties?.GridSpan?.Val?.Value ?? 1;
                var columnIndex = cells.Count;
                string value;

                var verticalMerge = properties?.VerticalMerge;
                if (verticalMerge != null && (verticalMerge.Val == null || verticalMerge.Val.Value == MergedCellValues.Continue))
                {
                    value = verticalMergeValues.TryGetValue(columnIndex, out var previous) ? previous : string.Empty;
                }
                else
                {
                    var parts = new List<string>();
                    foreach (var paragraph in cell.Elements<Paragraph>())
                    {
                        var part = (await RenderInlineAsync(paragraph, context, inTable: true)).Trim();
                        if (part.Length > 0)
                        {
                            parts.Add(part);
                        }
                    }

                    value = string.Join("<br>", parts);
                    verticalMergeValues[columnIndex] = value;
                }

                for (var index = 0; index < span; index++)
                {
                    cells.Add(value);
                }
            }

            if (cells.Any(cell => cell.Length > 0))
            {
                rows.Add(cells);
            }
        }

        if (rows.Count == 0)
        {
            return;
        }

        builder.Append('\n').Append(MarkdownTable.Render(rows[0], rows.Skip(1).ToList())).Append('\n');
    }

    protected virtual async Task<string> RenderInlineAsync(OpenXmlElement container, DocxContext context, bool inTable)
    {
        var builder = new StringBuilder();
        foreach (var child in container.ChildElements)
        {
            switch (child)
            {
                case Run run:
                    builder.Append(await RenderRunAsync(run, context, inTable));
                    break;
                case Hyperlink hyperlink:
                    var linkText = (await RenderInlineAsync(hyperlink, context, inTable)).Trim();
                    var url = ResolveHyperlink(hyperlink, context.MainPart);
                    builder.Append(string.IsNullOrEmpty(url) || linkText.Length == 0 ? linkText : $"[{linkText}]({url})");
                    break;
                case SimpleField or InsertedRun or SdtRun:
                    builder.Append(await RenderInlineAsync(child, context, inTable));
                    break;
                case SdtContentRun:
                    builder.Append(await RenderInlineAsync(child, context, inTable));
                    break;
            }
        }

        return builder.ToString();
    }

    protected virtual async Task<string> RenderRunAsync(Run run, DocxContext context, bool inTable)
    {
        var builder = new StringBuilder();
        foreach (var child in run.ChildElements)
        {
            switch (child)
            {
                case Text text:
                    builder.Append(text.Text);
                    break;
                case TabChar:
                    builder.Append('\t');
                    break;
                case Break or CarriageReturn:
                    builder.Append(inTable ? "<br>" : "\n");
                    break;
                case Drawing drawing:
                    builder.Append(await RenderDrawingAsync(drawing, context));
                    break;
            }
        }

        var value = builder.ToString();
        if (string.IsNullOrWhiteSpace(value) || value.StartsWith(ImagePlaceholder, StringComparison.Ordinal) || value.StartsWith("\n> ", StringComparison.Ordinal))
        {
            return value;
        }

        var properties = run.RunProperties;
        var bold = IsOn(properties?.Bold);
        var italic = IsOn(properties?.Italic);
        if (!bold && !italic)
        {
            return value;
        }

        var marker = bold && italic ? "***" : bold ? "**" : "*";
        var leading = value[..(value.Length - value.TrimStart().Length)];
        var trailing = value[value.TrimEnd().Length..];
        return leading + marker + value.Trim() + marker + trailing;
    }

    protected virtual async Task<string> RenderDrawingAsync(Drawing drawing, DocxContext context)
    {
        var embedId = drawing.Descendants<A.Blip>().FirstOrDefault()?.Embed?.Value;
        if (string.IsNullOrEmpty(embedId)
            || !context.MainPart.TryGetPartById(embedId, out var part)
            || part is not ImagePart imagePart)
        {
            return string.Empty;
        }

        if (!context.VisionAvailable)
        {
            return ImagePlaceholder;
        }

        if (context.VisionImagesUsed >= Options.MaxVisionImagesPerDocument)
        {
            context.Usage.AddSkipped();
            return ImagePlaceholder;
        }

        context.VisionImagesUsed++;
        try
        {
            using var imageStream = imagePart.GetStream();
            using var buffer = new MemoryStream();
            await imageStream.CopyToAsync(buffer, context.CancellationToken);
            var transcription = await Vision.TranscribeAsync(
                context.WorkspaceName,
                buffer.ToArray(),
                HooshvareVisionTranscriber.GetImageFormat(string.Empty, imagePart.ContentType),
                usage: context.Usage,
                cancellationToken: context.CancellationToken);

            return string.IsNullOrWhiteSpace(transcription)
                ? string.Empty
                : "\n\n" + transcription.Trim() + "\n\n";
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(exception, "Transcribing an embedded Word image failed; a placeholder is used instead.");
            return ImagePlaceholder;
        }
    }

    protected static int GetHeadingLevel(Paragraph paragraph, MainDocumentPart mainPart)
    {
        var properties = paragraph.ParagraphProperties;
        var directOutline = properties?.OutlineLevel?.Val?.Value;
        if (directOutline is >= 0 and < 6)
        {
            return directOutline.Value + 1;
        }

        var styleId = properties?.ParagraphStyleId?.Val?.Value;
        if (string.IsNullOrEmpty(styleId))
        {
            return 0;
        }

        if (string.Equals(styleId, "Title", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        if (styleId.StartsWith("Heading", StringComparison.OrdinalIgnoreCase)
            && int.TryParse(styleId["Heading".Length..], out var styleLevel)
            && styleLevel is >= 1 and <= 6)
        {
            return styleLevel;
        }

        var style = mainPart.StyleDefinitionsPart?.Styles?.Elements<Style>()
            .FirstOrDefault(candidate => candidate.StyleId?.Value == styleId);
        var styleOutline = style?.StyleParagraphProperties?.OutlineLevel?.Val?.Value;
        return styleOutline is >= 0 and < 6 ? styleOutline.Value + 1 : 0;
    }

    protected static (int Level, bool Ordered)? GetListInfo(Paragraph paragraph, MainDocumentPart mainPart)
    {
        var numbering = paragraph.ParagraphProperties?.NumberingProperties;
        var numberingId = numbering?.NumberingId?.Val?.Value;
        if (numberingId is null or 0)
        {
            return null;
        }

        var level = numbering!.NumberingLevelReference?.Val?.Value ?? 0;
        var definitions = mainPart.NumberingDefinitionsPart?.Numbering;
        var instance = definitions?.Elements<NumberingInstance>()
            .FirstOrDefault(candidate => candidate.NumberID?.Value == numberingId);
        var abstractId = instance?.AbstractNumId?.Val?.Value;
        var abstractNumbering = definitions?.Elements<AbstractNum>()
            .FirstOrDefault(candidate => candidate.AbstractNumberId?.Value == abstractId);
        var format = abstractNumbering?.Elements<Level>()
            .FirstOrDefault(candidate => candidate.LevelIndex?.Value == level)?.NumberingFormat?.Val;

        var ordered = format != null && format.Value != NumberFormatValues.Bullet && format.Value != NumberFormatValues.None;
        return (Math.Clamp(level, 0, 8), ordered);
    }

    protected static string? ResolveHyperlink(Hyperlink hyperlink, MainDocumentPart mainPart)
    {
        var id = hyperlink.Id?.Value;
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        return mainPart.HyperlinkRelationships.FirstOrDefault(relationship => relationship.Id == id)?.Uri?.ToString();
    }

    protected static bool IsOn(OnOffType? value) => value != null && (value.Val == null || value.Val.Value);

    protected sealed class DocxContext(
        MainDocumentPart mainPart,
        string workspaceName,
        bool visionAvailable,
        HooshvareConversionUsage usage,
        CancellationToken cancellationToken)
    {
        public MainDocumentPart MainPart { get; } = mainPart;
        public string WorkspaceName { get; } = workspaceName;
        public bool VisionAvailable { get; } = visionAvailable;
        public HooshvareConversionUsage Usage { get; } = usage;
        public CancellationToken CancellationToken { get; } = cancellationToken;
        public int VisionImagesUsed { get; set; }
    }
}
