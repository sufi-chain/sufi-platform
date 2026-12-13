namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare.Knowledge.Conversion;

/// <summary>
/// Converts one file format to Markdown. <see cref="HooshvareMarkdownConverter"/> picks the first handler whose
/// <see cref="CanHandle"/> matches and normalizes the result with <see cref="PersianTextNormalizer"/>.
/// </summary>
public interface IHooshvareFileToMarkdownHandler
{
    bool CanHandle(string extension, string mimeType);

    Task<string> ConvertAsync(HooshvareMarkdownConversionRequest request, CancellationToken cancellationToken = default);
}
