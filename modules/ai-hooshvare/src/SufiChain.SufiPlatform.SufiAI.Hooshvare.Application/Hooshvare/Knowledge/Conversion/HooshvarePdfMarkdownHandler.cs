using System.Globalization;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;
using SufiChain.SufiPlatform.SufiAI;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

/// <summary>
/// Per-page hybrid PDF conversion. Pages whose PdfPig text passes <see cref="PdfPageTextQualityGate"/> are cleaned up
/// by the chat model; every other page (including all Persian/Arabic pages) is rendered with PDFium and transcribed by
/// vision, with the PdfPig text passed as an unreliable hint. <c>&lt;!-- page N --&gt;</c> markers are kept for citations.
/// </summary>
[ExposeServices(typeof(IHooshvareFileToMarkdownHandler))]
public class HooshvarePdfMarkdownHandler : IHooshvareFileToMarkdownHandler, ITransientDependency
{
    public const int RenderDpi = 200;
    public const int TextPagesPerCleanupBatch = 4;
    private const int MaxHintLength = 4000;

    /// <summary>PDFium is not thread-safe; all renders in the process go through this gate.</summary>
    private static readonly SemaphoreSlim RenderGate = new(1, 1);

    protected HooshvareVisionTranscriber Vision { get; }
    protected ISufiAIChatService ChatService { get; }
    protected HooshvareKnowledgeOptions Options { get; }
    protected ILogger<HooshvarePdfMarkdownHandler> Logger { get; }

    public HooshvarePdfMarkdownHandler(
        HooshvareVisionTranscriber vision,
        ISufiAIChatService chatService,
        IOptions<HooshvareKnowledgeOptions> options,
        ILogger<HooshvarePdfMarkdownHandler> logger)
    {
        Vision = vision;
        ChatService = chatService;
        Options = options.Value;
        Logger = logger;
    }

    public virtual bool CanHandle(string extension, string mimeType) =>
        HooshvareKnowledgeLibraryConsts.PdfExtensions.Contains(extension)
        || string.Equals(mimeType, "application/pdf", StringComparison.OrdinalIgnoreCase);

    public virtual async Task<string> ConvertAsync(HooshvareMarkdownConversionRequest request, CancellationToken cancellationToken = default)
    {
        var pages = ExtractPages(request.Content);
        if (pages.Count == 0)
        {
            return string.Empty;
        }

        var visionPageBudget = Math.Max(0, Options.MaxVisionPagesPerPdf);
        if (visionPageBudget > 0 && pages.Any(page => page.Decision == PdfPageTextDecision.Render))
        {
            await Vision.EnsureAvailableAsync(request.WorkspaceName, request.FileName, cancellationToken);
            EnsureRenderingSupported(request.FileName);
        }

        var output = new StringBuilder();
        var textBatch = new List<PdfPageText>();
        var visionPagesUsed = 0;
        foreach (var page in pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (page.Decision == PdfPageTextDecision.Accept)
            {
                textBatch.Add(page);
                if (textBatch.Count >= TextPagesPerCleanupBatch)
                {
                    output.Append(await CleanUpTextPagesAsync(request, textBatch, cancellationToken)).Append("\n\n");
                    textBatch.Clear();
                }

                continue;
            }

            if (textBatch.Count > 0)
            {
                output.Append(await CleanUpTextPagesAsync(request, textBatch, cancellationToken)).Append("\n\n");
                textBatch.Clear();
            }

            if (visionPagesUsed >= visionPageBudget)
            {
                // Rejected PdfPig text is unreliable (often reversed Persian), so it is not indexed as a fallback.
                request.Usage.AddSkipped();
                output.Append(SkippedPageMarker(page.Number)).Append("\n\n");
                continue;
            }

            visionPagesUsed++;
            output.Append(PageMarker(page.Number)).Append('\n')
                .Append(await TranscribePageAsync(request, page, cancellationToken))
                .Append("\n\n");
        }

        if (textBatch.Count > 0)
        {
            output.Append(await CleanUpTextPagesAsync(request, textBatch, cancellationToken)).Append("\n\n");
        }

        if (request.Usage.SkippedParts > 0)
        {
            Logger.LogInformation(
                "PDF vision page limit reached; {SkippedPages} pages of {FileName} were not transcribed. Limit={Limit}",
                request.Usage.SkippedParts,
                request.FileName,
                visionPageBudget);
        }

        return output.ToString();
    }

    protected virtual List<PdfPageText> ExtractPages(byte[] content)
    {
        using var document = PdfDocument.Open(content);
        var pages = new List<PdfPageText>(document.NumberOfPages);
        foreach (var page in document.GetPages())
        {
            string text;
            try
            {
                text = ContentOrderTextExtractor.GetText(page) ?? string.Empty;
            }
            catch (Exception exception)
            {
                Logger.LogDebug(exception, "PdfPig could not extract text from page {PageNumber}; rendering it instead.", page.Number);
                text = string.Empty;
            }

            pages.Add(new PdfPageText(page.Number, text, PdfPageTextQualityGate.Classify(text)));
        }

        return pages;
    }

    protected virtual async Task<string> CleanUpTextPagesAsync(
        HooshvareMarkdownConversionRequest request,
        IReadOnlyList<PdfPageText> pages,
        CancellationToken cancellationToken)
    {
        var raw = string.Join(
            "\n\n",
            pages.Select(page => PageMarker(page.Number) + "\n" + page.Text.Trim()));

        try
        {
            var response = await ChatService.CompleteAsync(new SufiAIChatRequest
            {
                WorkspaceName = request.WorkspaceName,
                SystemPrompt = HooshvareKnowledgePrompts.PdfTextCleanup,
                Temperature = 0,
                Messages =
                {
                    new SufiAIChatMessage { Role = SufiAIChatRoles.User, Content = raw }
                }
            }, cancellationToken);

            request.Usage.AddCall(response.Usage?.InputTokens, response.Usage?.OutputTokens, response.Usage?.TotalTokens);
            var cleaned = HooshvareVisionTranscriber.StripCodeFence(response.Content);
            return string.IsNullOrWhiteSpace(cleaned) ? raw : cleaned;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(exception, "PDF text cleanup failed; indexing the extracted text as-is.");
            return raw;
        }
    }

    protected virtual async Task<string> TranscribePageAsync(
        HooshvareMarkdownConversionRequest request,
        PdfPageText page,
        CancellationToken cancellationToken)
    {
        byte[] image;
        await RenderGate.WaitAsync(cancellationToken);
        try
        {
            image = RenderPagePng(request.Content, page.Number - 1);
        }
        finally
        {
            RenderGate.Release();
        }

        var hint = page.Text.Trim();
        if (hint.Length > MaxHintLength)
        {
            hint = hint[..MaxHintLength];
        }

        return await Vision.TranscribeAsync(request.WorkspaceName, image, "png", hint, request.Usage, cancellationToken);
    }

    protected virtual void EnsureRenderingSupported(string fileName)
    {
        if (!IsRenderingSupported())
        {
            throw new BusinessException(AIHooshvareErrorCodes.KnowledgeConversionFailed)
                .WithData("FileName", fileName);
        }
    }

    private static bool IsRenderingSupported() =>
        OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS();

    private static byte[] RenderPagePng(byte[] pdf, int pageIndex)
    {
        if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
        {
            return RenderPagePngCore(pdf, pageIndex);
        }

        throw new PlatformNotSupportedException();
    }

    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("linux")]
    [SupportedOSPlatform("macos")]
    private static byte[] RenderPagePngCore(byte[] pdf, int pageIndex)
    {
        using var bitmap = PDFtoImage.Conversion.ToImage(pdf, pageIndex, options: new PDFtoImage.RenderOptions(Dpi: RenderDpi));
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    protected static string PageMarker(int pageNumber) =>
        "<!-- page " + pageNumber.ToString(CultureInfo.InvariantCulture) + " -->";

    protected static string SkippedPageMarker(int pageNumber) =>
        "<!-- page " + pageNumber.ToString(CultureInfo.InvariantCulture) + " skipped: vision page limit -->";

    protected sealed record PdfPageText(int Number, string Text, PdfPageTextDecision Decision);
}
