namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge;

/// <summary>
/// Converts an uploaded knowledge file (Markdown, text, Word, Excel, PDF, or image) into Markdown.
/// Only Markdown is ever indexed for <see cref="HooshvareRagSourceNames.HooshvareKnowledgeBase"/>.
/// Throws <see cref="Volo.Abp.BusinessException"/> with an <see cref="AIHooshvareErrorCodes"/> code on failure.
/// </summary>
public interface IHooshvareMarkdownConverter
{
    Task<string> ConvertAsync(HooshvareMarkdownConversionRequest request, CancellationToken cancellationToken = default);
}

public class HooshvareMarkdownConversionRequest
{
    public string FileName { get; set; } = string.Empty;

    public string MimeType { get; set; } = string.Empty;

    public byte[] Content { get; set; } = Array.Empty<byte>();

    /// <summary>Workspace whose vision-capable chat model reads PDFs and images.</summary>
    public string WorkspaceName { get; set; } = string.Empty;

    /// <summary>Filled by handlers with model calls, tokens, and parts skipped by cost limits.</summary>
    public HooshvareConversionUsage Usage { get; } = new();
}
